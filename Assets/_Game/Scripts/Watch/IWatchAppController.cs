internal interface IWatchAppController
{
    string AppId { get; }
    void Bind();
    void Open();
    void Close();
    bool HandleBack();
    void Dispose();
}
