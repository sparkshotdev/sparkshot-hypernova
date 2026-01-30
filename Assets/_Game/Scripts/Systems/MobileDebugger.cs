using UnityEngine;

namespace SparkShot.Systems
{
    /// <summary>
    /// KARA KUTU - HATALARI EKRANA BASAR
    /// </summary>
    public class MobileDebugger : MonoBehaviour
    {
        string myLog = "";
        bool showLog = true;
        Vector2 scrollPosition;

        void OnEnable()
        {
            Application.logMessageReceived += Log;
        }

        void OnDisable()
        {
            Application.logMessageReceived -= Log;
        }

        public void Log(string logString, string stackTrace, LogType type)
        {
            // Sadece Hata ve Uyarıları renklendir
            string color = type == LogType.Error || type == LogType.Exception ? "red" : "white";
            
            // Logu biriktir
            myLog = $"<color={color}>{logString}</color>\n" + myLog;
            
            // Çok uzamasın
            if (myLog.Length > 5000) myLog = myLog.Substring(0, 4000);
        }

        void OnGUI()
        {
            if (!showLog) return;

            // Yazı stili (Büyük olsun telefonda okunsun)
            GUIStyle style = new GUIStyle(GUI.skin.textArea);
            style.fontSize = 40; 
            style.richText = true;

            // Ekranı kaplayan alan
            GUILayout.BeginArea(new Rect(0, 0, Screen.width, Screen.height * 0.5f));
            
            scrollPosition = GUILayout.BeginScrollView(scrollPosition);
            GUILayout.Label(myLog, style);
            GUILayout.EndScrollView();
            
            GUILayout.EndArea();

            // Kapatma butonu
            if (GUI.Button(new Rect(0, Screen.height * 0.5f, 200, 100), "LOG TEMİZLE"))
            {
                myLog = "";
            }
        }
    }
}