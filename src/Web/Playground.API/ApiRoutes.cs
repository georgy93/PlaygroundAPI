namespace Playground.API;

public static class ApiRoutes
{
    public const string Root = "api";
    public const string Version = "v1";
    public const string Base = Root + "/" + Version;

    //public static class Posts
    //{
    //    private const string PostsControllerBase = Base + "/posts";

    //    public const string GetAll = PostsControllerBase;
    //    public const string Update = PostsControllerBase + "/{postId}";
    //    public const string Delete = PostsControllerBase + "/{postId}";
    //    public const string Get = PostsControllerBase + "/{postId}";
    //    public const string Create = PostsControllerBase;
    //}

    public static class Secret
    {
        private const string SecretControlerBase = Base + "/secret";

        public const string Get = SecretControlerBase + "/get";
        public const string CancellationTokenMap = SecretControlerBase + "/ct";
    }

    public static class Orders
    {
        private const string OrdersControllerBase = Base + "/orders";

        private const string OrderStatus = OrdersControllerBase + "/{orderId:long}/status";

        public const string GetAll = OrdersControllerBase;
        public const string Get = OrdersControllerBase + "/{orderId:long}";
        public const string Create = OrdersControllerBase;
        public const string CreateDraft = OrdersControllerBase + "/draft";
        public const string SetAwaitingValidation = OrderStatus + "/awaiting-validation";
        public const string SetStockConfirmed = OrderStatus + "/stock-confirmed";
        public const string SetStockRejected = OrderStatus + "/stock-rejected";
        public const string SetPaid = OrderStatus + "/paid";
        public const string Ship = OrderStatus + "/shipped";
        public const string Cancel = OrderStatus + "/cancelled";
    }

    public static class Notifications
    {
        private const string NotificationsControllerBase = Base + "/notifications";

        public const string Stream = NotificationsControllerBase + "/stream";
    }

    public static class Identity
    {
        private const string IdentityControlerBase = Base + "/identity";

        public const string Login = IdentityControlerBase + "/login";
        public const string Register = IdentityControlerBase + "/register";
        public const string Refresh = IdentityControlerBase + "/refresh";
        public const string Logout = IdentityControlerBase + "/logout";
        public const string LogoutAll = IdentityControlerBase + "/logout-all";
    }

    //public static class Tags
    //{
    //    private const string TagsControlerBase = Base + "/tags";

    //    public const string GetAll = TagsControlerBase;
    //    public const string Delete = TagsControlerBase + "/{tagName}";
    //    public const string Get = TagsControlerBase + "/{tagName}";
    //    public const string Create = TagsControlerBase;
    //}
}