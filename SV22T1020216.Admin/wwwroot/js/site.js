// Hiển thị ảnh được chọn từ input file lên thẻ img
function previewImage(input) {
    if (!input.files || !input.files[0]) return;
    const previewId = input.dataset.imgPreview;
    if (!previewId) return;
    const img = document.getElementById(previewId);
    if (!img) return;
    const reader = new FileReader();
    reader.onload = function (e) { img.src = e.target.result; };
    reader.readAsDataURL(input.files[0]);
}

// Tìm kiếm phân trang bằng AJAX
function paginationSearch(event, form, page) {
    if (event) event.preventDefault();
    if (!form) return;

    const url      = form.action;
    const method   = (form.method || 'GET').toUpperCase();
    const targetId = form.dataset.target;

    const formData = new FormData(form);
    formData.append('page', page);

    let fetchUrl = url;
    if (method === 'GET') {
        fetchUrl = url + '?' + new URLSearchParams(formData).toString();
    }

    let targetEl = null;
    if (targetId) {
        targetEl = document.getElementById(targetId);
        if (targetEl) {
            targetEl.innerHTML = '<div class="text-center py-4"><span>Đang tải dữ liệu...</span></div>';
        }
    }

    fetch(fetchUrl, {
        method: method,
        body:   method === 'GET' ? null : formData
    })
    .then(res => res.text())
    .then(html => {
        if (targetEl) targetEl.innerHTML = html;
    })
    .catch(() => {
        if (targetEl) {
            targetEl.innerHTML = '<div class="text-danger p-3">Không tải được dữ liệu</div>';
        }
    });
}

// Mở modal và load nội dung từ link vào modal
(function () {
    const modalEl = document.getElementById('dialogModal');
    if (!modalEl) return;

    const modalContent = modalEl.querySelector('.modal-content');

    modalEl.addEventListener('hidden.bs.modal', function () {
        modalContent.innerHTML = '';
    });

    window.openModal = function (event, link) {
        if (!link) return;
        if (event) event.preventDefault();

        const url = link.getAttribute('href');

        modalContent.innerHTML = '<div class="modal-body text-center py-5"><span>Đang tải dữ liệu...</span></div>';

        let modal = bootstrap.Modal.getInstance(modalEl);
        if (!modal) {
            modal = new bootstrap.Modal(modalEl, { backdrop: 'static', keyboard: false });
        }
        modal.show();

        fetch(url)
            .then(res => res.text())
            .then(html => {
                modalContent.innerHTML = html;

                // Bắt sự kiện submit của form trong modal
                // Sau khi POST thành công, server redirect -> fetch follow redirect
                // -> ta detect bằng data-redirect trên response hoặc check URL
                const form = modalContent.querySelector('form');
                if (form) {
                    form.addEventListener('submit', function (e) {
                        e.preventDefault();
                        submitModalForm(form, modal);
                    });
                }
            })
            .catch(() => {
                modalContent.innerHTML = '<div class="modal-body text-danger">Không tải được dữ liệu</div>';
            });
    };

    function submitModalForm(form, modal) {
        const formData = new FormData(form);

        fetch(form.action, {
            method: 'POST',
            body: formData
        })
        .then(res => {
            // fetch tự follow redirect, res.url là URL cuối cùng sau redirect
            // Nếu URL thay đổi (đã redirect) -> chuyển hướng toàn trang
            if (res.url && res.url !== window.location.href && !res.url.includes(form.action.replace('~', ''))) {
                modal.hide();
                window.location.href = res.url;
                return;
            }
            return res.text().then(html => {
                // Kiểm tra xem response có phải trang đầy đủ (có redirect về trang khác)
                // bằng cách check xem URL có thay đổi không
                if (res.redirected) {
                    modal.hide();
                    window.location.href = res.url;
                } else {
                    // Validation lỗi -> hiện lại trong modal
                    modalContent.innerHTML = html;
                    const newForm = modalContent.querySelector('form');
                    if (newForm) {
                        newForm.addEventListener('submit', function (e) {
                            e.preventDefault();
                            submitModalForm(newForm, modal);
                        });
                    }
                }
            });
        })
        .catch(() => {
            modalContent.innerHTML = '<div class="modal-body text-danger">Lỗi xử lý, vui lòng thử lại</div>';
        });
    }
})();
