// Dosya: Assets/_Project/Scripts/Core/GameState.cs
// Objeye eklenmez. Oyunun hangi durumda olduğunu tanımlayan enum.
namespace GameCore
{
    public enum GameState
    {
        Boot,       // Sistemler yeni açıldı, sahne henüz hazır değil
        MainMenu,   // Ana menü sahnesi
        Playing,    // Oyuncu serbestçe hareket ediyor
        Paused,     // Duraklatma menüsü açık, zaman durdu
        Dialogue,   // Diyalog kutusu açık, oyuncu hareket edemez
        Cutscene,   // Ara sahne (Timeline vb.), oyuncu hareket edemez
        Loading     // Sahne yükleniyor
    }
}
