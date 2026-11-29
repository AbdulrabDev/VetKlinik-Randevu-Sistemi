using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Services;

// API ve MCP entity yerine bu DTO'ları döndürür
public record VeterinerDto(int Id, string AdSoyad, string Uzmanlik, string Klinik, List<string> Hizmetler);
public record UygunSaatDto(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);
public record UygunVeterinerDto(int VeterinerId, string VeterinerAdi, List<string> Saatler);
public record AsiDto(int Id, string AsiAdi, DateTime YapilmaTarihi, DateTime? SonrakiDozTarihi);
public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);
public record RandevuDto(int Id, int EvcilHayvanId, int HizmetId, string Hayvan, string Hizmet, string Veteriner,
    DateTime Baslangic, int SureDakika, decimal Ucret, string Durum, string? MuayeneNotu);
public record HizmetRaporDto(string Hizmet, int RandevuSayisi, decimal Ciro);

public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "evcilHayvanId zorunludur.")]
    public int EvcilHayvanId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "hizmetId zorunludur.")]
    public int HizmetId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "veterinerId zorunludur.")]
    public int VeterinerId { get; set; }
    [Required]
    public DateTime Baslangic { get; set; }
}
