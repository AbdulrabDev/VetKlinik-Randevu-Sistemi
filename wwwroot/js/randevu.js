// Randevu formlarında uygun saatleri REST API'den (/api/randevular/uygun-saatler) çeker.
$(function () {
    var $slotlar = $('#slotlar');

    function sifirla() {
        $('#VeterinerId').val('');
        $('#Baslangic').val('');
        $('#gonder').prop('disabled', true);
        $('#secimOzet').addClass('d-none');
    }

    function yukle() {
        var hizmetId = $('#HizmetId').val();
        var tarih = $('#tarih').val();
        sifirla();

        if (!hizmetId || !tarih) {
            $slotlar.html('<div class="text-muted">Hizmet ve tarih seçin.</div>');
            return;
        }
        $slotlar.html('<div class="text-muted">Yükleniyor...</div>');

        $.getJSON('/api/randevular/uygun-saatler', { hizmetId: hizmetId, tarih: tarih })
            .done(function (liste) {
                $slotlar.empty();
                if (!liste.length) {
                    $slotlar.html('<div class="alert alert-warning mb-0">Bu hizmet ve tarih için uygun saat bulunamadı. Başka bir gün deneyin.</div>');
                    return;
                }
                $.each(liste, function (_, s) {
                    var saat = s.baslangic.substring(11, 16);
                    $('<button type="button" class="btn btn-outline-success btn-sm m-1"></button>')
                        .text(saat + ' · ' + s.veterinerAdi)
                        .data('slot', s)
                        .appendTo($slotlar);
                });
            })
            .fail(function () {
                $slotlar.html('<div class="alert alert-danger mb-0">Uygun saatler alınamadı.</div>');
            });
    }

    $slotlar.on('click', 'button', function () {
        var s = $(this).data('slot');
        $slotlar.find('button').removeClass('active');
        $(this).addClass('active');
        $('#VeterinerId').val(s.veterinerId);
        $('#Baslangic').val(s.baslangic);
        $('#secimOzet').removeClass('d-none')
            .text('Seçilen: ' + s.baslangic.substring(11, 16) + ' - ' + s.bitis.substring(11, 16) + ' · ' + s.veterinerAdi);
        $('#gonder').prop('disabled', false);
    });

    $('#HizmetId, #tarih').on('change', yukle);
    if ($('#HizmetId').val() && $('#tarih').val()) yukle();
});
