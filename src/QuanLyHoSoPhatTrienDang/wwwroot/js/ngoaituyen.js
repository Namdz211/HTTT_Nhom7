// Hàng đợi thao tác ngoại tuyến dùng IndexedDB + mã hóa WebCrypto AES-GCM (mục 10.3)
(function () {
    const DB_NAME = 'QLHSPTD_OfflineDB';
    const STORE_NAME = 'HangDoi';
    const KEY_STORAGE = 'QLHSPTD_SessionAesKey';

    function capNhatTrangThaiMang() {
        const badge = document.getElementById('trang-thai-mang');
        if (!badge) return;
        if (navigator.onLine) {
            badge.className = 'badge bg-success';
            badge.textContent = 'Trực tuyến';
        } else {
            badge.className = 'badge bg-warning text-dark';
            badge.textContent = 'Ngoại tuyến (IndexedDB)';
        }
    }

    function moDb() {
        return new Promise((resolve, reject) => {
            if (!window.indexedDB) return reject('Không hỗ trợ IndexedDB');
            const req = indexedDB.open(DB_NAME, 1);
            req.onupgradeneeded = () => {
                if (!req.result.objectStoreNames.contains(STORE_NAME)) {
                    req.result.createObjectStore(STORE_NAME, { keyPath: 'maThaoTac' });
                }
            };
            req.onsuccess = () => resolve(req.result);
            req.onerror = () => reject(req.error);
        });
    }

    async function layKhoaWebCrypto() {
        if (!window.crypto || !window.crypto.subtle) return null;
        let rawBase64 = sessionStorage.getItem(KEY_STORAGE);
        if (!rawBase64) {
            const k = await crypto.subtle.generateKey({ name: 'AES-GCM', length: 256 }, true, ['encrypt', 'decrypt']);
            const exported = await crypto.subtle.exportKey('raw', k);
            rawBase64 = btoa(String.fromCharCode(...new Uint8Array(exported)));
            sessionStorage.setItem(KEY_STORAGE, rawBase64);
            return k;
        }
        const bytes = Uint8Array.from(atob(rawBase64), c => c.charCodeAt(0));
        return crypto.subtle.importKey('raw', bytes, { name: 'AES-GCM' }, false, ['encrypt', 'decrypt']);
    }

    async function luuHangDoiNgoaiTuyen(thaoTac) {
        const db = await moDb();
        const key = await layKhoaWebCrypto();
        let record = { maThaoTac: thaoTac.maThaoTac, thoiGian: Date.now() };
        const json = JSON.stringify(thaoTac);
        if (key) {
            const iv = crypto.getRandomValues(new Uint8Array(12));
            const cipher = await crypto.subtle.encrypt({ name: 'AES-GCM', iv }, key, new TextEncoder().encode(json));
            record.iv = Array.from(iv);
            record.cipher = Array.from(new Uint8Array(cipher));
        } else {
            record.raw = json;
        }
        return new Promise((resolve, reject) => {
            const tx = db.transaction(STORE_NAME, 'readwrite');
            tx.objectStore(STORE_NAME).put(record);
            tx.oncomplete = () => resolve(true);
            tx.onerror = () => reject(tx.error);
        });
    }

    async function dongBoKhiCoMang() {
        if (!navigator.onLine) return;
        try {
            const db = await moDb();
            const records = await new Promise((resolve, reject) => {
                const tx = db.transaction(STORE_NAME, 'readonly');
                const req = tx.objectStore(STORE_NAME).getAll();
                req.onsuccess = () => resolve(req.result || []);
                req.onerror = () => reject(req.error);
            });
            if (records.length === 0) return;

            const key = await layKhoaWebCrypto();
            const hangDoi = [];
            for (const r of records.sort((a, b) => a.thoiGian - b.thoiGian)) {
                if (r.raw) {
                    hangDoi.push(JSON.parse(r.raw));
                } else if (key && r.iv && r.cipher) {
                    const plainBuf = await crypto.subtle.decrypt(
                        { name: 'AES-GCM', iv: new Uint8Array(r.iv) },
                        key,
                        new Uint8Array(r.cipher));
                    hangDoi.push(JSON.parse(new TextDecoder().decode(plainBuf)));
                }
            }
            if (hangDoi.length === 0) return;

            const resp = await fetch('/DongBo/DongBoHangDoi', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(hangDoi)
            });
            if (resp.ok) {
                const txClear = db.transaction(STORE_NAME, 'readwrite');
                txClear.objectStore(STORE_NAME).clear();
            }
        } catch {
            // Bỏ qua nếu chưa đăng nhập hoặc khóa phiên hết hạn
        }
    }

    window.QLHS_NgoaiTuyen = { luuHangDoiNgoaiTuyen, dongBoKhiCoMang };
    window.addEventListener('online', () => { capNhatTrangThaiMang(); dongBoKhiCoMang(); });
    window.addEventListener('offline', capNhatTrangThaiMang);
    document.addEventListener('DOMContentLoaded', () => { capNhatTrangThaiMang(); dongBoKhiCoMang(); });
})();
