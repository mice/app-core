using System;

/// <summary>
/// 跨平台统一存储抽象（通常用于持久化数据区，如 PersistentDataPath）
/// 所有路径均为相对路径（相对于存储根目录）
/// </summary>
public interface IStorage
{
    // 目录操作
    bool DirectoryExists(string relativePath);
    void CreateDirectory(string relativePath);

    // 读取操作（异步回调风格，适合移动端避免阻塞主线程）
    void ReadBinary(string relativePath, Action<int, byte[]> onCompleted);  // int: 错误码，0=成功
    void ReadText(string relativePath, Action<int, string> onCompleted);

    // 写入操作（同步，适合小文件）
    void WriteBinary(string relativePath, byte[] data);
}
