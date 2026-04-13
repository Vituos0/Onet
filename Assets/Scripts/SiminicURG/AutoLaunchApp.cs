using UnityEngine;
using System.Diagnostics;
using System.IO;

public class AutoLaunchApp : MonoBehaviour
{
    public string appPath = @"C:\Đường_Dẫn_Của_Bạn\App.exe";
    private Process externalProcess;

    void Awake()
    {
        LaunchAppHidden(); // Gọi hàm chạy ngầm
    }

    // ==============================
    // HÀM MỚI: Chạy app ngầm
    // ==============================
    void LaunchAppHidden()
    {
        try
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = appPath;
            startInfo.WorkingDirectory = Path.GetDirectoryName(appPath);

            startInfo.UseShellExecute = false;          // Bắt buộc phải false để ẩn cửa sổ
            startInfo.CreateNoWindow = true;            // Không tạo cửa sổ
            startInfo.WindowStyle = ProcessWindowStyle.Hidden; // Ẩn hoàn toàn

            externalProcess = Process.Start(startInfo);

            UnityEngine.Debug.Log("Đã khởi chạy ứng dụng ở chế độ ngầm!");
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError("Lỗi khởi chạy: " + e.Message);
        }
    }

    // ==============================
    // Tự động tắt khi thoát game
    // ==============================
    void OnApplicationQuit()
    {
        try
        {
            if (externalProcess != null && !externalProcess.HasExited)
            {
                externalProcess.Kill();
                UnityEngine.Debug.Log("Đã tự động tắt ứng dụng đi kèm.");
            }
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError("Không thể tắt app: " + e.Message);
        }
    }
}