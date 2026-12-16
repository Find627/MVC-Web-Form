/* 后台管理公共交互：弹窗新增/修改、图片上传预览、AJAX 保存、删除确认、列表局部刷新 */
(function () {
    'use strict';

    function qs(selector, root) { return (root || document).querySelector(selector); }
    function qsa(selector, root) { return Array.prototype.slice.call((root || document).querySelectorAll(selector)); }

    // 把 "~/Uploads/xxx.png" 转成浏览器可访问的根相对路径
    function resolveUrl(path) {
        if (!path) return '';
        if (path.indexOf('~/') === 0) {
            var base = document.documentElement.dataset.nbaBaseUrl || '/';
            return base + path.slice(2);
        }
        return path;
    }

    // 在表单中按名称（忽略大小写）查找控件，用于把 data-json 的数据填回弹窗
    function findField(form, name) {
        var lower = (name || '').toLowerCase();
        for (var i = 0; i < form.elements.length; i++) {
            var el = form.elements[i];
            if (el.name && el.name.toLowerCase() === lower) return el;
        }
        return null;
    }

    function clearFormMessage(form) {
        var msg = qs('[data-form-msg]', form);
        if (msg) msg.textContent = '';
    }

    function setFormMessage(form, text) {
        var msg = qs('[data-form-msg]', form);
        if (msg) msg.textContent = text || '';
    }

    // 图片预览：src 为空时显示占位文字
    function setPreview(form, src) {
        var img = qs('[data-preview]', form);
        var empty = qs('[data-preview-empty]', form);
        if (!img) return;
        if (src) {
            img.src = resolveUrl(src);
            img.style.display = 'block';
            if (empty) empty.style.display = 'none';
        } else {
            img.removeAttribute('src');
            img.style.display = 'none';
            if (empty) empty.style.display = 'block';
        }
    }

    function clearFileInput(form) {
        var input = qs('[data-file-input]', form);
        if (input) input.value = '';
    }

    function openModal(modal) {
        if (!modal) return;
        modal.classList.add('open');
        modal.setAttribute('aria-hidden', 'false');
        document.body.classList.add('modal-open');
        var first = modal.querySelector('input:not([type=hidden]):not([type=file]), select, textarea');
        if (first) setTimeout(function () { first.focus(); }, 30);
    }

    function closeModal(modal) {
        if (!modal) return;
        modal.classList.remove('open');
        modal.setAttribute('aria-hidden', 'true');
        if (!qs('.modal.open')) document.body.classList.remove('modal-open');
        // 关闭时撤销图片预览产生的临时地址，避免内存占用
        qsa('[data-preview]', modal).forEach(function (img) {
            if (img.src && img.src.indexOf('blob:') === 0) {
                URL.revokeObjectURL(img.src);
                img.removeAttribute('src');
            }
        });
    }

    // 新增模式：清空表单与图片，标题改为"添加XX"
    function openForCreate(modal) {
        var form = qs('form[data-ajax-form]', modal);
        if (!form) { openModal(modal); return; }
        form.reset();
        var idField = findField(form, 'Id');
        if (idField) idField.value = '0';
        clearFileInput(form);
        var imageField = form.getAttribute('data-image-field');
        var pathField = imageField ? findField(form, imageField) : null;
        if (pathField) pathField.value = '';
        setPreview(form, '');
        clearFormMessage(form);
        var title = qs('[data-modal-title]', modal);
        if (title) title.textContent = modal.getAttribute('data-add-title') || '新增';
        openModal(modal);
    }

    // 修改模式：解析 data-json，把该行数据填进弹窗表单
    function openForEdit(modal, data) {
        var form = qs('form[data-ajax-form]', modal);
        if (!form) { openModal(modal); return; }
        form.reset();
        clearFileInput(form);
        Object.keys(data).forEach(function (key) {
            var field = findField(form, key);
            if (field && data[key] !== null && data[key] !== undefined) {
                field.value = data[key];
            }
        });
        var imageField = form.getAttribute('data-image-field');
        setPreview(form, imageField ? data[imageField] : '');
        clearFormMessage(form);
        var title = qs('[data-modal-title]', modal);
        if (title) title.textContent = modal.getAttribute('data-edit-title') || '修改';
        openModal(modal);
    }

    // 保存/删除后重新读取当前页面，只替换列表区域，实现不刷新页面更新列表
    function refreshList(selector) {
        var target = qs(selector || '#listArea');
        if (!target) { window.location.reload(); return; }
        return fetch(window.location.href, { headers: { 'X-Requested-With': 'XMLHttpRequest' }, cache: 'no-store' })
            .then(function (resp) { return resp.text(); })
            .then(function (html) {
                var doc = new DOMParser().parseFromString(html, 'text/html');
                var fresh = doc.querySelector(selector || '#listArea');
                if (fresh) target.innerHTML = fresh.innerHTML;
                else window.location.reload();
            });
    }

    function showToast(text) {
        var toast = qs('#toast');
        if (!toast) return;
        toast.textContent = text;
        toast.classList.add('show');
        clearTimeout(toast._timer);
        toast._timer = setTimeout(function () { toast.classList.remove('show'); }, 2600);
    }

    function parseJsonSafe(text) {
        try { return JSON.parse(text); } catch (e) { return null; }
    }

    // ---------------- 事件：打开/关闭弹窗 ----------------
    document.addEventListener('click', function (e) {
        var closeBtn = e.target.closest('[data-close-modal]');
        if (closeBtn) {
            closeModal(closeBtn.closest('.modal'));
            return;
        }

        // 修改按钮：带 data-json 的行数据
        var editBtn = e.target.closest('[data-edit]');
        if (editBtn) {
            var editModal = qs(editBtn.getAttribute('data-modal-open') || '');
            var data = parseJsonSafe(editBtn.getAttribute('data-json') || '{}');
            if (editModal && data) openForEdit(editModal, data);
            else showToast('无法读取该行数据，请刷新后重试');
            return;
        }

        // 添加按钮
        var openBtn = e.target.closest('[data-modal-open]');
        if (openBtn) {
            var modal = qs(openBtn.getAttribute('data-modal-open') || '');
            if (!modal) return;
            if (openBtn.getAttribute('data-mode') === 'add') openForCreate(modal);
            else openModal(modal);
            return;
        }

        // 删除按钮：先弹确认框
        var deleteBtn = e.target.closest('[data-delete]');
        if (deleteBtn) {
            pendingDelete = {
                url: deleteBtn.getAttribute('data-url'),
                refresh: deleteBtn.getAttribute('data-refresh') || '#listArea',
                kind: deleteBtn.getAttribute('data-kind') || '记录',
                name: deleteBtn.getAttribute('data-name') || ''
            };
            var confirmBox = qs('#confirmModal');
            if (!confirmBox) return;
            var text = qs('[data-confirm-text]', confirmBox);
            if (text) {
                text.textContent = '确定要删除' + pendingDelete.kind + '「' + pendingDelete.name + '」吗？删除后无法恢复。';
            }
            var confirmMsg = qs('[data-confirm-msg]', confirmBox);
            if (confirmMsg) confirmMsg.textContent = '';
            openModal(confirmBox);
            return;
        }
    });

    // ---------------- 事件：图片选择后即时预览 ----------------
    document.addEventListener('change', function (e) {
        var fileInput = e.target.closest('[data-file-input]');
        if (!fileInput) return;
        var form = fileInput.closest('form');
        if (!form) return;
        var file = fileInput.files && fileInput.files[0];
        if (!file) {
            // 取消选择后回到表单里保存的原图路径
            var imageField = form.getAttribute('data-image-field');
            var pathField = imageField ? findField(form, imageField) : null;
            setPreview(form, pathField ? pathField.value : '');
            return;
        }
        if (!/^image\//.test(file.type)) {
            setFormMessage(form, '请选择图片文件（jpg / png / gif / webp）');
            fileInput.value = '';
            return;
        }
        if (file.size > 4 * 1024 * 1024) {
            setFormMessage(form, '图片大小不能超过 4MB');
            fileInput.value = '';
            return;
        }
        clearFormMessage(form);
        setPreview(form, URL.createObjectURL(file));
    });

    // ---------------- 事件：AJAX 保存表单 ----------------
    document.addEventListener('submit', function (e) {
        var form = e.target.closest('form[data-ajax-form]');
        if (!form) return;
        e.preventDefault();

        var msg = qs('[data-form-msg]', form);
        if (msg) msg.textContent = '';
        var submitBtn = form.querySelector('button[type=submit]');
        var oldText = submitBtn ? submitBtn.textContent : '';
        if (submitBtn) { submitBtn.disabled = true; submitBtn.textContent = '保存中…'; }

        fetch(form.action, {
            method: 'POST',
            body: new FormData(form),
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        }).then(function (resp) {
            return resp.text();
        }).then(function (text) {
            var result = parseJsonSafe(text);
            if (!result) throw new Error('bad response');
            if (!result.success) {
                setFormMessage(form, result.message || '保存失败，请重试');
                return;
            }
            var modal = form.closest('.modal');
            closeModal(modal);
            return refreshList(form.getAttribute('data-refresh') || '#listArea').then(function () {
                showToast(result.message || '保存成功');
            });
        }).catch(function () {
            setFormMessage(form, '保存失败，请检查网络或稍后重试');
        }).then(function () {
            if (submitBtn) { submitBtn.disabled = false; submitBtn.textContent = oldText; }
        });
    });

    // ---------------- 事件：确认删除 ----------------
    var pendingDelete = null;
    document.addEventListener('click', function (e) {
        var okBtn = e.target.closest('[data-confirm-ok]');
        if (!okBtn) return;
        var confirmBox = okBtn.closest('.modal');
        if (!pendingDelete || !pendingDelete.url) return;

        var msg = qs('[data-confirm-msg]', confirmBox);
        if (msg) msg.textContent = '';
        var oldText = okBtn.textContent;
        okBtn.disabled = true;
        okBtn.textContent = '删除中…';

        fetch(pendingDelete.url, {
            method: 'POST',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        }).then(function (resp) {
            return resp.text();
        }).then(function (text) {
            var result = parseJsonSafe(text);
            if (!result) throw new Error('bad response');
            if (!result.success) {
                if (msg) msg.textContent = result.message || '删除失败，请重试';
                return;
            }
            var refreshTarget = pendingDelete.refresh;
            pendingDelete = null;
            closeModal(confirmBox);
            return refreshList(refreshTarget).then(function () {
                showToast(result.message || '删除成功');
            });
        }).catch(function () {
            if (msg) msg.textContent = '删除失败，请检查网络或稍后重试';
        }).then(function () {
            okBtn.disabled = false;
            okBtn.textContent = oldText;
        });
    });

    // ---------------- 事件：Esc 关闭最上层弹窗 ----------------
    document.addEventListener('keydown', function (e) {
        if (e.key !== 'Escape') return;
        var opened = qsa('.modal.open');
        if (opened.length) closeModal(opened[opened.length - 1]);
    });
})();
