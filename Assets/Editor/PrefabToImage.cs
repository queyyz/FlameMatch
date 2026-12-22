using UnityEngine;
using UnityEditor;
using System.IO;

public class PrefabToImage
{
    // สร้างเมนูเมื่อคลิกขวาที่ไฟล์ในโฟลเดอร์ Assets
    [MenuItem("Assets/Save Prefab as PNG")]
    static void SavePreview()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            Debug.LogWarning("กรุณาเลือก Prefab ก่อนใช้งานครับ");
            return;
        }

        // ดึงภาพ Thumbnail ของ Prefab ที่ Unity สร้างไว้
        Texture2D tex = AssetPreview.GetAssetPreview(selected);
        
        if (tex != null)
        {
            // แปลงเป็นไฟล์ PNG พื้นหลังใส
            byte[] bytes = tex.EncodeToPNG();
            string path = Application.dataPath + "/" + selected.name + "_Icon.png";
            File.WriteAllBytes(path, bytes);
            AssetDatabase.Refresh(); // รีเฟรชหน้าต่างเพื่อให้เห็นไฟล์ใหม่
            Debug.Log("บันทึกภาพสำเร็จ: " + path);
        }
        else
        {
            Debug.LogWarning("Unity ยังโหลดภาพพรีวิวไม่เสร็จ ลองกดซ้ำอีกครั้งครับ");
        }
    }
}