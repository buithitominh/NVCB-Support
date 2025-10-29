// wwwroot/js/hsnv.app.js
(function ($, window, document) {
    'use strict';

    /* ========== COMMON HELPERS ========== */
    function readEncryptedHref(id) {
        var $a = $('#' + id);
        return $a.length ? $a.attr('href') : null;
    }
    function getRoutes() {
        var endConfirmHref = readEncryptedHref('route-endconfirm');
        var nopConfirmHref = readEncryptedHref('route-nopconfirm');

        if (!endConfirmHref || !nopConfirmHref) {
            var $r = $('#routes');
            endConfirmHref = endConfirmHref || ($r.data('endConfirmUrl') || null);
            nopConfirmHref = nopConfirmHref || ($r.data('nopConfirmUrl') || null);
        }
        return {
            endConfirm: endConfirmHref,
            endPost: $('#endDetailForm').attr('action'),
            nopConfirm: nopConfirmHref,
            nopPost: $('#nopLuuForm').attr('action'),
            createPost: $('#createDetailForm').attr('action')
        };
    }
    function getDefaults() {
        var $d = $('#defaults');
        return { idcbcs: $d.data('idcbcs'), iddoi: $d.data('iddoi') };
    }
    function ensureJsonOrRedirect(xhr) {
        var ct = (xhr.getResponseHeader && xhr.getResponseHeader('Content-Type')) || '';
        if (ct.toLowerCase().indexOf('application/json') === -1) {
            window.location = (xhr && xhr.responseURL) || '/Account/Login';
            return false;
        }
        return true;
    }
    function yearFromDateInput(val) {
        if (!val) return '';
        var d = new Date(val);
        return isNaN(d.getTime()) ? '' : d.getFullYear();
    }
    function hrefFromTrigger($btn, fallbackUrl, qsObj) {
        var aSel = $btn.data('href');
        if (aSel) {
            var $a = $(aSel);
            if ($a.length) return $a.attr('href');
        }
        if (fallbackUrl && qsObj) {
            var q = $.param(qsObj);
            return fallbackUrl + (fallbackUrl.indexOf('?') >= 0 ? '&' : '?') + q;
        }
        return null;
    }
    function ajaxForm($form, onOk) {
        var $btn = $form.find('button[type="submit"]').prop('disabled', true);
        var $alert = $form.find('.alert,.js-alert').first();
        if (!$alert.length) $alert = $('#globalAlert');
        $.ajax({
            url: $form.attr('action'),
            type: ($form.attr('method') || 'POST'),
            data: $form.serialize(),
            headers: { 'Accept': 'application/json' }
        }).done(function (res, _t, xhr) {
            if (!ensureJsonOrRedirect(xhr)) return;
            if (res && res.ok) { if (onOk) onOk(res); }
            else { $alert.removeClass('d-none').text((res && (res.message || res.error)) || 'Không thể lưu.'); }
        }).fail(function () {
            $alert.removeClass('d-none').text('Có lỗi khi lưu.');
        }).always(function () { $btn.prop('disabled', false); });
    }

    // ======= helpers chung =======
    function __afToken() {
        var $t = $("#__af input[name='__RequestVerificationToken']");
        return $t.length ? $t.val() : "";
    }
    function postJson(url, data) {
        data = data || {};
        if (!data.__RequestVerificationToken) data.__RequestVerificationToken = __afToken();
        return $.ajax({ url, type: "POST", data, headers: { "Accept": "application/json" } });
    }

    /* ========== CBCS <-> ĐỘI CASCADE (dùng cho các modal) ========== */
    function loadCbcsForModal($modal, iddoi, selectedId) {
        var $cbcs = $modal.find('select[name="IDCBCS"]');
        if (!$cbcs.length) return;

        $cbcs.prop('disabled', true).empty()
            .append($('<option>', { value: '', text: '-- chọn --' }));

        if (!iddoi) { $cbcs.prop('disabled', false); return; }

        var url = readEncryptedHref('route-cbcs');
        if (!url) { console.warn('Không tìm thấy route CBCSByDoi'); $cbcs.prop('disabled', false); return; }

        $.ajax({ url: url, type: 'GET', data: { iddoi: iddoi }, headers: { 'Accept': 'application/json' } })
            .done(function (res) {
                if (!res || !res.ok) return;
                res.items.forEach(function (it) { $cbcs.append($('<option>', { value: it.id, text: it.text })); });
                if (selectedId != null && selectedId !== '') $cbcs.val(String(selectedId));
            })
            .fail(function () { console.error('Lỗi tải CBCS'); })
            .always(function () { $cbcs.prop('disabled', false); });
    }
    function bindDoiCbcsCascade($modal) {
        if ($modal.data('cascade-bound')) return;
        $modal.data('cascade-bound', true);

        $modal.on('change', 'select[name="IDDOI"]', function () {
            var iddoi = $(this).val();
            loadCbcsForModal($modal, iddoi, null);
        });
        $modal.on('shown.bs.modal', function () {
            var iddoi = $modal.find('select[name="IDDOI"]').val();
            var selected = $modal.find('select[name="IDCBCS"]').val();
            if (iddoi) loadCbcsForModal($modal, iddoi, selected); // <- sửa typo iddoi
        });
    }
    $(function () {
        ['#createHSNVModal', '#editHSNVModal', '#createDetailModal', '#editDetailModal']
            .forEach(function (sel) {
                var $m = $(document).find(sel);
                if ($m.length) bindDoiCbcsCascade($m);
                $(document).on('shown.bs.modal', sel, function () { bindDoiCbcsCascade($(this)); });
            });
    });

    /* ========== HSNV Details (create/end/nộp lưu/edit) ========== */
    $(function () {
        var ROUTES = getRoutes();
        var DEFAULTS = getDefaults();

        // create detail prefill
        $('#createDetailModal').on('shown.bs.modal', function () {
            var $m = $(this);
            var idcbcs = (DEFAULTS.idcbcs != null) ? String(DEFAULTS.idcbcs) : '';
            if (DEFAULTS.iddoi != null) {
                var iddoi = String(DEFAULTS.iddoi);
                $m.find('select[name="IDDOI"]').val(idoi);
                loadCbcsForModal($m, iddoi, idcbcs);
            }
        });
        $('#createDetailForm').on('submit', function (e) {
            e.preventDefault();
            var $form = $(this), $alert = $('#createDetailAlert').addClass('d-none').empty();
            var $btn = $form.find('button[type="submit"]').prop('disabled', true);
            $.ajax({ url: ROUTES.createPost, type: 'POST', data: $form.serialize(), headers: { 'Accept': 'application/json' } })
                .done(function (res, _t, xhr) {
                    if (!ensureJsonOrRedirect(xhr)) return;
                    if (res && res.ok) { $('#createDetailModal').modal('hide'); location.reload(); }
                    else $alert.removeClass('d-none').text((res && res.message) || 'Không thể lưu chi tiết.');
                }).fail(function () { $alert.removeClass('d-none').text('Có lỗi xảy ra.'); })
                .always(function () { $btn.prop('disabled', false); });
        });

        // end (auto/manual)
        $(document).on('click', '.js-end', function (e) {
            e.preventDefault();
            var $btn = $(this);
            var sodk = $btn.data('sodk'), namdk = $btn.data('namdk'), tap = $btn.data('tap'), loai = Number($btn.data('loai')) || 0;

            if (loai === 1) {
                $('#endDetailAlert').addClass('d-none').text('');
                $('#lblInfo').text(sodk + '/' + namdk + ' - tập ' + tap);
                $('#lblSoKT').text('…'); $('#lblNgayKT').text('…');

                var url = hrefFromTrigger($btn, ROUTES.endConfirm, { sodk: sodk, namdk: namdk, tap: tap });
                if (!url) { alert('Không tìm thấy URL xác nhận kết thúc.'); return; }

                $.ajax({ url: url, type: 'GET', headers: { 'Accept': 'application/json' } })
                    .done(function (res, _t, xhr) {
                        if (!ensureJsonOrRedirect(xhr)) return;
                        if (res && res.ok) {
                            $('#lblSoKT').text(res.soKT); $('#lblNgayKT').text(res.ngayKetThuc);
                            $('#hdSodk').val(res.sodk); $('#hdNamdk').val(res.namdk); $('#hdTap').val(res.tap);
                            $('#endDetailModal').modal('show');
                        } else alert(res?.message || 'Không thể tải xác nhận.');
                    }).fail(function () { alert('Lỗi khi gọi EndDetailConfirm.'); });
            } else {
                $('#endDetailManualAlert').addClass('d-none').text('');
                $('#manSodk').val(sodk); $('#manNamdk').val(namdk); $('#manTap').val(tap);
                var today = new Date().toISOString().substr(0, 10);
                $('#txtSoKT').val(''); $('#dtNgayKT').val(today); $('#dtNgayNop').val('');
                $('#endDetailManualModal').modal('show');
            }
        });
        $('#btnEndConfirm').on('click', function () {
            var $form = $('#endDetailForm'), $alert = $('#endDetailAlert').addClass('d-none').empty(), $btn = $(this).prop('disabled', true);
            var postUrl = $form.attr('action') || '/HSNV/EndDetail'; if (postUrl.indexOf('/c/') === 0) postUrl = '/HSNV/EndDetail';
            $.ajax({ url: postUrl, type: 'POST', data: $form.serialize(), headers: { 'Accept': 'application/json' } })
                .done(function (res, _t, xhr) {
                    if (!ensureJsonOrRedirect(xhr)) return;
                    if (res && res.ok) { $('#endDetailModal').modal('hide'); location.reload(); }
                    else $alert.removeClass('d-none').text(res?.message || 'Không thể kết thúc tập.');
                }).fail(function () { $alert.removeClass('d-none').text('Có lỗi khi lưu.'); })
                .always(function () { $btn.prop('disabled', false); });
        });

        // nộp lưu
        $(document).on('click', '.js-nopluu', function (e) {
            e.preventDefault();
            var $btn = $(this), sodk = $btn.data('sodk'), namdk = $btn.data('namdk'), tap = $btn.data('tap');
            $('#nopLuuAlert').addClass('d-none').text(''); $('#lblNopInfo').text(sodk + '/' + namdk + ' - tập ' + tap); $('#lblNgayNop').text('…');
            var url = hrefFromTrigger($btn, ROUTES.nopConfirm, { sodk: sodk, namdk: namdk, tap: tap });
            if (!url) { alert('Không tìm thấy URL xác nhận nộp lưu.'); return; }

            $.ajax({ url: url, type: 'GET', headers: { 'Accept': 'application/json' } })
                .done(function (res, _t, xhr) {
                    if (!ensureJsonOrRedirect(xhr)) return;
                    if (res && res.ok) {
                        $('#lblNopInfo').text(res.sodk + '/' + res.namdk + ' - tập ' + res.tap);
                        $('#ipNgayNop').val(res.ngayNopLuu);
                        $('#hdNopSodk').val(res.sodk); $('#hdNopNamdk').val(res.namdk); $('#hdNopTap').val(res.tap);
                        $('#nopLuuModal').modal('show');
                    } else alert(res?.message || 'Không thể tải xác nhận nộp lưu.');
                }).fail(function () { alert('Lỗi khi gọi NopLuuConfirm.'); });
        });
        $('#btnNopConfirm').on('click', function () {
            var $form = $('#nopLuuForm'), $alert = $('#nopLuuAlert').addClass('d-none').empty(), $btn = $(this).prop('disabled', true);
            var postUrl = $form.attr('action') || '/HSNV/NopLuu'; if (postUrl.indexOf('/c/') === 0) postUrl = '/HSNV/NopLuu';
            $.ajax({ url: postUrl, type: 'POST', data: $form.serialize(), headers: { 'Accept': 'application/json' } })
                .done(function (res, _t, xhr) {
                    if (!ensureJsonOrRedirect(xhr)) return;
                    if (res && res.ok) { $('#nopLuuModal').modal('hide'); location.reload(); }
                    else $alert.removeClass('d-none').text(res?.message || 'Không thể nộp lưu.');
                }).fail(function () { $alert.removeClass('d-none').text('Có lỗi khi lưu.'); })
                .always(function () { $btn.prop('disabled', false); });
        });

        // edit detail
        $(document).on('click', '.js-edit-detail, .js-edit', function (e) {
            e.preventDefault();
            var $link = $(this);
            var url = (function () { var aSel = $link.data('href'); if (aSel) { var $a = $(aSel); if ($a.length) return $a.attr('href'); } return null; })();
            if (!url) { alert('Không tìm thấy URL Edit.'); return; }
            $('#editDetailAlert').addClass('d-none').text('');
            $.ajax({ url: url, type: 'GET', headers: { 'Accept': 'application/json' } })
                .done(function (res, _t, xhr) {
                    if (!ensureJsonOrRedirect(xhr)) return;
                    if (!res || !res.ok) { alert(res?.message || 'Không thể tải dữ liệu.'); return; }
                    $('#edSodk').val(res.sodk); $('#edNamdk').val(res.namdk); $('#edTap').val(res.tap);
                    $('#edCBCS').val(res.idcbcs ?? '').trigger('change');
                    $('#edDOI').val(res.iddoi ?? '').trigger('change');
                    $('#edNoiDung').val(res.noidung || '');
                    $('#editDetailModal').modal('show');
                }).fail(function () { alert('Lỗi khi tải dữ liệu sửa.'); });
        });
        $('#editDetailForm').on('submit', function (e) {
            e.preventDefault();
            var $form = $(this), $alert = $('#editDetailAlert').addClass('d-none').empty();
            ajaxForm($form, function () { $('#editDetailModal').modal('hide'); location.reload(); });
        });

        // edit HSNV header
        $('#editHSNVModal').on('shown.bs.modal', function () {
            var $m = $(this), d = $('#defaults'), iddoi = d.data('iddoi'), idcbcs = d.data('idcbcs');
            if (iddoi != null) {
                iddoi = String(iddoi);
                $m.find('select[name="IDDOI"]').val(iddoi);
                loadCbcsForModal($m, iddoi, (idcbcs != null ? String(idcbcs) : ''));
            }
        });
        $('#editHSNVForm').on('submit', function (e) {
            e.preventDefault();
            var $form = $(this), $alert = $('#editHSNVAlert').addClass('d-none').empty();
            var $btn = $form.find('button[type="submit"]').prop('disabled', true);
            $.ajax({ url: $form.attr('action'), type: 'POST', data: $form.serialize(), headers: { 'Accept': 'application/json' } })
                .done(function (res, _t, xhr) {
                    if (!ensureJsonOrRedirect(xhr)) return;
                    if (res && res.ok) { $('#editHSNVModal').modal('hide'); location.reload(); }
                    else $alert.removeClass('d-none').text((res && res.message) || 'Cập nhật không thành công.');
                }).fail(function () { $alert.removeClass('d-none').text('Có lỗi khi lưu.'); })
                .always(function () { $btn.prop('disabled', false); });
        });

        // create HSNV (loại 1 tự đăng ký)
        var $dataCreate = $('#create-hsnv-data');
        var nextSoDK = $dataCreate.length ? (Number($dataCreate.data('nextSodk')) || null) : null;
        var TU_LOAI_ID = 1;
        function isTuDangKySelected() { return Number($('#cboLoaiHS').val()) === TU_LOAI_ID; }
        function applyTuDangKyMode() {
            var tu = isTuDangKySelected(), $so = $('#txtSoDK'), $nam = $('#txtNamDK'), $ngay = $('#dtNgayLap');
            if (tu) {
                if (nextSoDK != null) $so.val(nextSoDK);
                var y = yearFromDateInput($ngay.val()); if (y) $nam.val(y);
                $so.prop('readonly', true).addClass('bg-light'); $nam.prop('readonly', true).addClass('bg-light');
            } else { $so.val('').prop('readonly', false).removeClass('bg-light'); $nam.val('').prop('readonly', false).removeClass('bg-light'); }
        }
        $('#createHSNVModal').on('shown.bs.modal', applyTuDangKyMode);
        $(document).on('change', '#cboLoaiHS', applyTuDangKyMode);
        $(document).on('change', '#dtNgayLap', function () { if (isTuDangKySelected()) { var y = yearFromDateInput($(this).val()); if (y) $('#txtNamDK').val(y); } });
        $(document).on('keypress', '#createHSNVForm', function (e) { if (e.which === 13) { e.preventDefault(); $('#btnCreateHSNV').click(); } });
        window.HSNV_Create = function () {
            var $form = $('#createHSNVForm'), $alert = $('#createHSNVAlert').addClass('d-none').empty(), $btn = $('#btnCreateHSNV').prop('disabled', true);
            if (!$form.length) { console.error('[hsnv.app] createHSNVForm not found'); return; }
            $.ajax({ url: $form.attr('action'), type: 'POST', data: $form.serialize(), headers: { 'Accept': 'application/json' } })
                .done(function (res, _t, xhr) {
                    if (!ensureJsonOrRedirect(xhr)) return;
                    if (res && res.ok) { var dest = res.redirect || ('/HSNV/Details/' + (res.sodk || res.id || $('#txtSoDK').val())); window.location = dest; }
                    else $alert.removeClass('d-none').text((res && res.message) || 'Không thể lưu hồ sơ.');
                }).fail(function () { $alert.removeClass('d-none').text('Có lỗi xảy ra.'); })
                .always(function () { $btn.prop('disabled', false); });
        };
        $(document).on('click', '#btnCreateHSNV', function () { window.HSNV_Create(); });
    });

    /* ========== CBCS MODAL (create/edit) ========== */
    window.hsnv = window.hsnv || {};
    hsnv.cbcs = (function () {
        const $modal = $("#modal-cbcs");
        function openCreate() { $.get("/CBCS/CreateModal", function (html) { $modal.html(html).modal("show"); bindForm(); }); }
        function openEdit(id) { $.get("/CBCS/EditModal", { id }, function (html) { $modal.html(html).modal("show"); bindForm(); }); }
        function bindForm() {
            const $form = $modal.find("#cbcs-form");
            $form.on("blur", "input[name='Hoten']", function () {
                const hoten = $(this).val(), id = $form.find("input[name='IDCBCS']").val() || 0;
                if (!hoten) return;
                $.get("/CBCS/IsNameTaken", { hoten: hoten, id: id }, function (taken) {
                    const $span = $form.find("span[data-valmsg-for='Hoten']");
                    if (taken === true) $span.text("Tên đã tồn tại (*).");
                    else if ($span.text().includes("Tên đã tồn tại")) $span.text("");
                });
            });
            $form.on("submit", function (e) {
                e.preventDefault();
                const data = $form.serialize(), $btn = $form.find(".btn-save-cbcs").prop("disabled", true);
                $.ajax({
                    url: $form.attr("action"),
                    type: "POST",
                    data: data,
                    headers: { "Accept": "application/json" }
                })
                    .done(function (res, _t, xhr) {
                        // nếu server trả HTML (hết phiên…), chuyển thẳng sang URL đó
                        var ct = (xhr.getResponseHeader("Content-Type") || "").toLowerCase();
                        if (ct.indexOf("application/json") === -1) {
                            window.location = xhr.responseURL || "/Account/Login";
                            return;
                        }

                        if (res && res.ok) {
                            // 1) server trả sẵn redirect
                            if (res.redirect) {
                                window.location = res.redirect;
                            }
                            // 2) server trả về id mới tạo -> sang Summary
                            else if (res.id) {
                                window.location = "/TochuCB/Summary/" + res.id;
                            }
                            // 3) fallback
                            else {
                                window.location.reload();
                            }
                        } else if (res && res.html) {
                            $modal.html(res.html);
                            bindForm();
                        } else {
                            alert(res?.message || "Không rõ kết quả.");
                        }
                    })
                    .fail(function () { alert("Lỗi khi lưu."); })
                    .always(function () { $btn.prop("disabled", false); });

            });
        }
        function wireEvents() {
            $(document).on("click", ".js-add-cbcs", function () { openCreate(); });
            $(document).on("click", ".js-edit-cbcs", function () { var id = $(this).data("id"); if (id) openEdit(id); });
        }
        return { init: wireEvents };
    })();
    $(function () { if (hsnv && hsnv.cbcs) hsnv.cbcs.init(); });

    /* ========== USER modal (create/edit/delete) ========== */
    $(function () {
        const $modal = $("#modal-user");
        function bindForm() {
            const $form = $modal.find("#user-form");
            $form.on("click", ".js-toggle-pass", function () {
                const $input = $form.find("input[name='Passsword']");
                $input.attr("type", $input.attr("type") === "password" ? "text" : "password");
                $(this).find("i").toggleClass("fa-eye fa-eye-slash");
            });
            $form.on("submit", function (e) {
                e.preventDefault();
                $.post($form.attr("action"), $form.serialize())
                    .done(res => { if (res.ok) location.reload(); else if (res.html) { $modal.html(res.html); bindForm(); } })
                    .fail(() => alert("Lỗi khi lưu."));
            });
        }
        $(document).on("click", ".js-add-user", function () { $.get("/Account/CreateModal", html => { $modal.html(html).modal("show"); bindForm(); }); });
        $(document).on("click", ".js-edit-user", function () { $.get("/Account/EditModal", { id: $(this).data("id") }, html => { $modal.html(html).modal("show"); bindForm(); }); });
        $(document).on("click", ".js-del-user", function () {
            if (!confirm("Xóa tài khoản này?")) return;
            $.post("/Account/Delete", { id: $(this).data("id") })
                .done(res => { if (res.ok) location.reload(); })
                .fail(() => alert("Lỗi khi xóa."));
        });
    });

    /* ========== TCCB – Đơn vị công tác (create/edit) – HỢP NHẤT ========== */
    // mở modal tạo mới (nút .js-u-add)
    $(document).on("click", ".js-u-add", function () {
        var url = $(this).data("url"); // /TochuCB/UnitHistoryCreate?idcbcs=...
        $.get(url, function (html) {
            $("#modal-host").html(html);
            var $m = $("#unitModal").modal("show");

            function toggleLoai() {
                var isOut = $m.find("input[name=LoaiDonVi]:checked").val() === "out";
                $m.find("#grp-doi").toggleClass("d-none", isOut);
                $m.find("#grp-donvi").toggleClass("d-none", !isOut);
                if (isOut) $m.find("#uh-IDDOI").val(""); else $m.find("#uh-IDDONVI").val("");
            }
            $m.on("change", "input[name=LoaiDonVi]", toggleLoai);
            $m.on("shown.bs.modal", toggleLoai);

            // submit AJAX
            $m.on("submit", "#unitForm", function (e) {
                e.preventDefault();
                var $f = $(this), $alert = $("#unitAlert").addClass("d-none").empty();
                var $btn = $f.find("button[type=submit]").prop("disabled", true);
                $.ajax({ url: $f.attr("action"), type: "POST", data: $f.serialize(), headers: { "Accept": "application/json" } })
                    .done(function (res) { if (res && res.ok) { $m.modal("hide"); location.reload(); } else { $alert.removeClass("d-none").text(res?.message || "Không lưu được (DB)."); } })
                    .fail(function () { $alert.removeClass("d-none").text("Có lỗi khi lưu."); })
                    .always(function () { $btn.prop("disabled", false); });
            });
        });
    });

    // ======= mở bất kỳ modal nào via data-url (dùng 1 class duy nhất) =======
    $(document).on("click", ".js-open-modal", function () {
        var url = $(this).data("url");
        $.get(url, function (html) {
            $("#modal-host").html(html);
            $(".modal:visible").modal("hide");
            var $m = $("#modal-host .modal").modal("show");

            // gắn các behavior đặc thù sau khi modal render
            if ($m.is("#unitModal")) bindUnitModal($m);
            /*if ($m.is("#rankModal")) bindRefSelects($m);*/
            if ($m.is("#trainingModal")) bindRefSelects($m);
        });
    });

    // ======= submit mọi form trong modal bằng AJAX (class .js-ajax-form cũng ok) =======
    $(document).on("submit", "#modal-host form, .js-ajax-form", function (e) {
        e.preventDefault();
        var $f = $(this), $btn = $f.find("button[type=submit]").prop("disabled", true);
        var $alert = $f.find(".alert"); if (!$alert.length) $alert = $("#globalAlert");
        var fd = new FormData($f[0]);
        if (!fd.has("__RequestVerificationToken")) fd.append("__RequestVerificationToken", __afToken());

        $.ajax({
            url: $f.attr("action"),
            type: "POST",
            data: fd,
            processData: false,
            contentType: false,
            headers: { "Accept": "application/json" }
        }).done(function (res) {
            if (res && res.ok) { $(".modal:visible").modal("hide"); location.reload(); }
            else $alert.removeClass("d-none").text((res && (res.message || res.error)) || "Không lưu được.");
        }).fail(function () { $alert.removeClass("d-none").text("Có lỗi khi lưu."); })
            .always(function () { $btn.prop("disabled", false); });
    });

    // ======= xóa bản ghi (dùng data-url) =======
    $(document).on("click", ".js-del", function () {
        var url = $(this).data("url");
        if (!confirm("Xóa bản ghi này?")) return;
        postJson(url).done(function (res) {
            if (res && res.ok) location.reload();
            else alert(res?.message || "Không xóa được.");
        }).fail(function () { alert("Có lỗi khi xóa."); });
    });

    // ======= Unit modal: toggle + load DONVI + thêm nhanh DONVI =======
    function bindUnitModal($m) {
        function toggle() {
            var isOut = $m.find("input[name=LoaiDonVi]:checked").val() === "out";
            $m.find(".js-internal").toggleClass("d-none", isOut);
            $m.find(".js-external").toggleClass("d-none", !isOut);
            if (isOut) {
                $m.find("select[name=iddoi]").val("");
                // nạp đơn vị ngoài nếu chưa có
                var $sel = $m.find(".js-donvi");
                if ($sel.children("option").length <= 1) loadDonvi($sel);
            } else {
                $m.find("select[name=iddonvi]").val("");
            }
        }
        function loadDonvi($sel) {
            $.get("/TochuCB/DonviItems", function (res) {
                if (!res || !res.ok) return;
                $sel.empty().append($("<option>", { value: "", text: "-- chọn --" }));
                res.items.forEach(it => $sel.append($("<option>", { value: it.id, text: it.text })));
            });
        }
        $m.on("change", "input[name=LoaiDonVi]", toggle);
        toggle();

        // thêm nhanh DONVI
        $m.on("click", ".js-donvi-add", function () {
            var name = prompt("Nhập tên đơn vị ngoài:");
            if (!name) return;
            $.post("/TochuCB/DonviAdd",
                { __RequestVerificationToken: $("#__af input[name='__RequestVerificationToken']").val(), name: name },
                function (res) {
                    if (res && res.ok) {
                        $.get("/TochuCB/DonviItems", function (r2) {
                            if (!r2 || !r2.ok) return;
                            var $sel = $m.find(".js-donvi").empty().append($("<option>", { value: "", text: "-- chọn --" }));
                            r2.items.forEach(it => $sel.append($("<option>", { value: it.id, text: it.text })));
                            $sel.val(String(res.id));
                        });
                    } else alert(res?.message || "Không thêm được đơn vị.");
                });
        });
    }

    // ======= Loader cho các combobox tham chiếu trong modal rank/training =======
    function bindRefSelects($m) {
        $m.find('select.js-ref').each(function () {
            // dùng helper global đã hợp nhất
            window.RefItem.reloadSelect($(this), $(this).data('value'));
        });
    }

    (function () {
        if (!window['pdfjsLib']) return;

        // cấu hình worker (nếu tự host, đổi sang đường dẫn trong wwwroot)
        pdfjsLib.GlobalWorkerOptions.workerSrc = '/lib/pdfjs/pdf.worker.min.js';

        function renderThumb(el, url) {
            // lấy kích thước container để scale trang 1 vừa khít
            const w = el.clientWidth || 80, h = el.clientHeight || 110;
            pdfjsLib.getDocument(url).promise
                .then(pdf => pdf.getPage(1))
                .then(page => {
                    const v0 = page.getViewport({ scale: 1 });
                    const scale = Math.min(w / v0.width, h / v0.height);
                    const viewport = page.getViewport({ scale });

                    const canvas = document.createElement('canvas');
                    canvas.width = viewport.width;
                    canvas.height = viewport.height;
                    const ctx = canvas.getContext('2d');

                    el.innerHTML = '';
                    el.appendChild(canvas);
                    return page.render({ canvasContext: ctx, viewport }).promise;
                })
                .catch(() => {
                    el.innerHTML = '<div class="fallback"><i class="fas fa-file-pdf"></i></div>';
                });
        }

        document.querySelectorAll('.pdf-thumb[data-pdf]').forEach(el => {
            const url = el.getAttribute('data-pdf');
            if (url) renderThumb(el, url);
        });
    })();

    $(document).on('click', '#btnFilter', function (e) {
        e.preventDefault();
        $('#filterForm').submit(); // để trình duyệt tự giữ /c/<token>
    });

    // Chống vô tình disable select:
    $('#filter-doi, #filter-chucvu').prop('disabled', false);


    $(document).on('shown.bs.modal', '#coreModal', function () {
        $(this).find('.js-ref').each(function () {
            var $sel = $(this), cat = $sel.data('cat');
            if (cat) $.get('/TochuCB/RefItems', { category: cat }, function (res) {
                if (res && res.ok) {
                    $sel.empty().append($('<option>', { value: '', text: '-- chọn --' }));
                    res.items.forEach(it => $sel.append($('<option>', { value: it.id, text: it.text })));
                    var s = String($sel.data('selected') || '');
                    if (s) $sel.val(s);
                }
            });
        });
    });

    // ===== RefItems utilities (dùng chung cho Core/Rank/Training) =====
    (function ($) {
        'use strict';

        // ---- helper: nạp combo RefItem cho 1 <select>
        function refLoad($sel, selectedVal) {
            const cat = $sel.data('cat');
            if (!cat) return;

            $.get('/TochuCB/RefItems', { category: cat })
                .done(function (res) {
                    if (!res || !res.ok) return;
                    $sel.empty().append($('<option>', { value: '', text: '-- chọn --' }));
                    res.items.forEach(function (it) {
                        $sel.append($('<option>', { value: it.id, text: it.text }));
                    });
                    const v = selectedVal ?? $sel.data('value');
                    if (v != null && v !== '') $sel.val(String(v));
                });
        }

        // ---- chỉ 1 nơi nạp dữ liệu khi modal show
        $(document)
            .off('shown.bs.modal.ref') // tránh gắn trùng
            .on('shown.bs.modal.ref', '.modal', function () {
                $(this).find('select.js-ref').each(function () {
                    refLoad($(this), $(this).data('value'));
                });
            });

        // ---- chỉ 1 nơi xử lý nút "+": dùng document delegation
        $(document)
            .off('click.refAdd', '.js-ref-add')
            .on('click.refAdd', '.js-ref-add', function (e) {
                e.preventDefault();
                e.stopPropagation(); // tránh bubble tới nơi khác còn gắn handler
                const cat = $(this).data('cat');
                const $modal = $(this).closest('.modal');
                const token = $modal.find('input[name="__RequestVerificationToken"]').val()
                    || $('form#__af input[name="__RequestVerificationToken"]').val(); // fallback

                const name = prompt('Nhập mục mới:');
                if (!name) return;

                // tránh double-click
                const $btn = $(this).prop('disabled', true);

                $.post('/TochuCB/RefItemsAdd', {
                    __RequestVerificationToken: token,
                    category: cat,
                    name: name
                })
                    .done(function (res) {
                        if (res && res.ok) {
                            // reload combo trong đúng modal & chọn ngay item mới
                            const $sel = $modal.find('select.js-ref[data-cat="' + cat + '"]');
                            refLoad($sel, String(res.id));
                        } else {
                            alert((res && res.message) || 'Không thêm được.');
                        }
                    })
                    .fail(function () {
                        alert('Có lỗi khi thêm mới.');
                    })
                    .always(function () {
                        $btn.prop('disabled', false);
                    });
            });

        // ---- (tuỳ chọn) public API: chỉ để nạp lại select, KHÔNG gắn handler click nữa
        window.RefItem = {
            reloadSelect: function ($sel, selectedVal) { refLoad($sel, selectedVal); },
            reloadByCategoryInModal: function ($modal, cat, selectedVal) {
                const $sel = $modal.find('select.js-ref[data-cat="' + cat + '"]');
                refLoad($sel, selectedVal);
            }
        };

    })(jQuery);

    // Summary TCCB
    (function () {
        // Khởi tạo các select js-ref nếu bạn có hsnv.app.js để nạp RefItem
        if (typeof window.initRefSelect === 'function') {
            // data-cat: KTNV, QUY_HOACH, KET_LUAN_CHINH_TRI
            document.querySelectorAll('select.js-ref').forEach(function (el) {
                const val = '@(Model.DaoTaoKTNVId?.ToString() ?? Model.QuyHoachId?.ToString() ?? Model.KetLuanChinhTriId?.ToString() ?? "")';
                window.initRefSelect(el, {
                    selected: el.name === 'DaoTaoKTNVId' ? '@Model.DaoTaoKTNVId'
                        : el.name === 'QuyHoachId' ? '@Model.QuyHoachId'
                            : el.name === 'KetLuanChinhTriId' ? '@Model.KetLuanChinhTriId' : ''
                });
            });
        }

        // Bắt click mở modal
        document.addEventListener('click', async function (e) {
            const btn = e.target.closest('.js-open-resume');
            if (!btn) return;

            const url = btn.dataset.url;
            const $modal = $('#resumeModal');
            $modal.modal('show');
            const $body = $modal.find('.modal-body');
            $body.html('<div class="text-center text-muted py-5">Đang tải...</div>');

            try {
                const res = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
                const html = await res.text();
                $body.html(html);
            } catch (err) {
                $body.html('<div class="alert alert-danger">Không tải được dữ liệu. Vui lòng thử lại.</div>');
            }
        });
    })();


    // Rank edit

})(jQuery, window, document);
