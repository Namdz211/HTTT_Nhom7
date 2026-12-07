(function () {
    const oTim = document.getElementById("tim-chuc-nang");
    const sidebar = document.getElementById("thuc-don-chinh");
    if (oTim && sidebar) {
        const boDau = (s) => (s || "")
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/đ/g, "d")
            .replace(/Đ/g, "D")
            .toLowerCase();

        oTim.addEventListener("input", function () {
            const tuKhoa = boDau(this.value.trim());
            const cacNhom = sidebar.querySelectorAll(".sidebar-nhom");
            cacNhom.forEach(nhom => {
                const links = nhom.querySelectorAll("a.nav-link");
                const collapseEl = nhom.querySelector(".collapse");
                let soKhop = 0;

                links.forEach(a => {
                    const text = boDau(a.textContent + " " + (a.dataset.tukhoa || ""));
                    const khop = !tuKhoa || text.includes(tuKhoa);
                    a.classList.toggle("d-none", !khop);
                    if (khop) soKhop++;
                });

                nhom.classList.toggle("d-none", tuKhoa.length > 0 && soKhop === 0);
                if (collapseEl && window.bootstrap && window.bootstrap.Collapse) {
                    const bsCol = bootstrap.Collapse.getOrCreateInstance(collapseEl, { toggle: false });
                    if (tuKhoa.length > 0 && soKhop > 0) {
                        bsCol.show();
                    } else if (!tuKhoa) {
                        if (nhom.dataset.macDinh === "1") bsCol.show();
                        else bsCol.hide();
                    }
                }
            });
        });

        // Phím tắt Ctrl+K để nhảy nhanh vào ô tìm chức năng
        document.addEventListener("keydown", function (e) {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
                e.preventDefault();
                oTim.focus();
                oTim.select();
            }
        });
    }
})();
