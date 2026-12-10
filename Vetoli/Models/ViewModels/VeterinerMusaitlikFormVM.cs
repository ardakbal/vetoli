using System.ComponentModel.DataAnnotations;

namespace Vetoli.Models.ViewModels
{
    public class GunlukMusaitlikSatirVM
    {
        public DayOfWeek Gun { get; set; }

        public string GunAdi { get; set; } = string.Empty;

        public bool AktifMi { get; set; }

        [DataType(DataType.Time)]
        public TimeSpan? BaslangicSaati { get; set; }

        [DataType(DataType.Time)]
        public TimeSpan? BitisSaati { get; set; }
    }

    public class VeterinerMusaitlikFormVM : IValidatableObject
    {
        public int VeterinerId { get; set; }
        public int KlinikId { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public string HekimUnvanAdSoyad { get; set; } = string.Empty;

        public TimeSpan KlinikAcilisSaati { get; set; }
        public TimeSpan KlinikKapanisSaati { get; set; }

        public List<GunlukMusaitlikSatirVM> Gunler { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Gunler == null || Gunler.Count == 0)
            {
                yield return new ValidationResult("Haftalık gün listesi boş gönderilemez.");
                yield break;
            }

            for (int i = 0; i < Gunler.Count; i++)
            {
                var satir = Gunler[i];
                if (!satir.AktifMi)
                {
                    continue;
                }

                if (!satir.BaslangicSaati.HasValue)
                {
                    yield return new ValidationResult(
                        $"{satir.GunAdi} günü için başlangıç saati giriniz.",
                        [$"Gunler[{i}].BaslangicSaati"]);
                }

                if (!satir.BitisSaati.HasValue)
                {
                    yield return new ValidationResult(
                        $"{satir.GunAdi} günü için bitiş saati giriniz.",
                        [$"Gunler[{i}].BitisSaati"]);
                }

                if (satir.BaslangicSaati.HasValue && satir.BitisSaati.HasValue &&
                    satir.BitisSaati.Value <= satir.BaslangicSaati.Value)
                {
                    yield return new ValidationResult(
                        $"{satir.GunAdi} bitiş saati, başlangıç saatinden sonra olmalıdır.",
                        [$"Gunler[{i}].BitisSaati"]);
                }
            }
        }
    }
}

