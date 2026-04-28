using System.Collections.Generic;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// İş emri / reçete kaynağı için soyutlama.
    /// Prototip aşamasında InMemory implementasyonu kullanılır.
    /// İleride DB'ye geçildiğinde sadece bu interface'i implement eden yeni bir sınıf eklenir.
    /// </summary>
    public interface IRecipeRepository
    {
        /// <summary>Tüm açık iş emirlerini döner.</summary>
        IList<Recipe> Listele();

        /// <summary>ID ile iş emrini getirir.</summary>
        Recipe Getir(string id);
    }
}
