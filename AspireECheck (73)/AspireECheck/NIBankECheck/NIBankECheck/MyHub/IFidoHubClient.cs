
namespace NIBankECheck.MyHub
{
    /// <summary>
    /// FidoHub 客戶端方法介面（強型別 SignalR）
    /// </summary>
    public interface IFidoHubClient
    {
        Task ReceiveDirectMessage(string message);
        Task ReceiveGroupMessage(string fromUsername, string message);
        Task ReceiveUserMessage(string message);
        Task UserConnected(string connectionId);
        Task MemberJoined(string username, int count);
        Task ClientRegistered(object info);
        Task Notify(object?[] msgs);
        Task ReceiveSigningStatus(object status); // ← 加入這行


        // 新增：需要回覆的直接訊息
        Task ReceiveDirectMessageWithReply(string correlationId, string message);
    }

    public interface INotificationHubClient
    {
        /// <summary>一般系統通知</summary>
        Task ReceiveNotification(string title, string message, string level);  // level: info/warn/error

        /// <summary>待辦事項數量更新</summary>
        Task UpdateTodoCount(int count);

        /// <summary>強制登出</summary>
        Task ForceLogout(string reason);

        /// <summary>系統維護廣播</summary>
        Task SystemMaintenance(DateTimeOffset scheduledAt, string message);
    }

    public interface ITaskFlowHubClient
    {
        /// <summary>流程狀態變更通知</summary>
        Task FlowStatusChanged(string taskFlowName, string currentNode, string action);

        /// <summary>CheckOut 鎖定通知（告知其他人此流程已被鎖定）</summary>
        Task FlowLockedBy(string taskFlowName, string operatorName);

        /// <summary>CheckIn 解鎖通知</summary>
        Task FlowUnlocked(string taskFlowName);

        /// <summary>流程完成通知</summary>
        Task FlowCompleted(string taskFlowName, string objectName);

        /// <summary>流程被拒絕通知</summary>
        Task FlowRejected(string taskFlowName, string reason);

        /// <summary>下一個節點的待辦推送</summary>
        Task NewTaskArrived(string taskFlowName, string node, string objectName);
    }

    public interface IChatHubClient
    {
        /// <summary>收到聊天室訊息</summary>
        Task ReceiveMessage(string roomId, string fromUser, string message, DateTimeOffset sentAt);

        /// <summary>有人進入聊天室</summary>
        Task UserJoined(string roomId, string username);

        /// <summary>有人離開聊天室</summary>
        Task UserLeft(string roomId, string username);

        /// <summary>對方正在輸入</summary>
        Task UserTyping(string roomId, string username, bool isTyping);

        /// <summary>訊息已讀回執</summary>
        Task MessageRead(string messageId, string byUser);
    }

    public interface IDashboardHubClient
    {
        /// <summary>更新統計數字</summary>
        Task UpdateStats(int pendingCount, int completedToday, int failedToday);

        /// <summary>推送新進票據事件</summary>
        Task NewCheckReceived(string checkNo, string payingBkCod, int amt);

        /// <summary>推送圖表資料更新</summary>
        Task ChartDataUpdated(string chartId, object data);

        /// <summary>錯誤警示</summary>
        Task Alert(string code, string message, string severity);
    }

    public interface IFidoSigningHubClient
    {
        /// <summary>簽署請求送出</summary>
        Task SigningRequested(string transactionId, string requestedBy);

        /// <summary>某成員完成簽署</summary>
        Task MemberSigned(string transactionId, string username, int signedCount, int requiredCount);

        /// <summary>所有人簽署完成</summary>
        Task AllSigned(string transactionId, string pkcs7Base64);

        /// <summary>簽署逾時</summary>
        Task SigningTimeout(string transactionId);

        /// <summary>簽署被拒絕</summary>
        Task SigningRejected(string transactionId, string rejectedBy, string reason);
    }
}
