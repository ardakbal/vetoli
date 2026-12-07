// Türkçe (tr-TR) ondalık ayracı (örn: 4,2 veya 1.250,50) için jQuery Validation uyarlaması
(function ($) {
    if (!$ || !$.validator) {
        return;
    }

    var trSayiKalibi = /^(?:-?\d+|-?\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/;

    function trSayiyaCevir(deger) {
        return Number(deger.replace(/\./g, "").replace(",", "."));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || trSayiKalibi.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        if (this.optional(element)) {
            return true;
        }
        if (!trSayiKalibi.test(value)) {
            return false;
        }
        var sayi = trSayiyaCevir(value);
        return !isNaN(sayi) && sayi >= param[0] && sayi <= param[1];
    };
})(window.jQuery);

