using Microsoft.AspNetCore.Identity;

namespace WebProgramlama_odev.Models.Entities;

// Identity'nin kullanıcı tablosunu (AspNetUsers) bir sütunla genişletiyoruz.
public class ApplicationUser : IdentityUser
{
    public string AdSoyad { get; set; } = "";

    public List<EvcilHayvan> EvcilHayvanlar { get; set; } = [];
}