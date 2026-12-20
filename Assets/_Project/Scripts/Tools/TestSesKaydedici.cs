// Dosya: Assets/_Project/Scripts/Tools/TestSesKaydedici.cs
// Objeye elle eklenmez. TestKaydedici bunu AudioListener'ın olduğu objeye (Main Camera) kendisi ekler.
// Görevi: oyunun son ses karışımını okuyup TestKaydedici'ye iletmek. Sesi değiştirmez.
#if UNITY_EDITOR
using UnityEngine;

namespace GameCore
{
    public class TestSesKaydedici : MonoBehaviour
    {
        internal volatile TestKaydedici Owner;

        // Unity bunu ses iş parçacığında çağırır; burada Unity nesnesi karşılaştırması (==) yapılmaz.
        private void OnAudioFilterRead(float[] data, int channels)
        {
            TestKaydedici owner = Owner;
            if (!ReferenceEquals(owner, null)) owner.OnAudioSamples(data, channels);
        }
    }
}
#endif
