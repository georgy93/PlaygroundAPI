namespace Playground.IntegrationTests.Configuration;

using Xunit;

[CollectionDefinition]
public sealed class IdentityCollection : ICollectionFixture<TestHost>;

[CollectionDefinition]
public sealed class OrdersCollection : ICollectionFixture<TestHost>;

[CollectionDefinition]
public sealed class NotificationsCollection : ICollectionFixture<TestHost>;

[CollectionDefinition]
public sealed class SwaggerCollection : ICollectionFixture<TestHost>;

[CollectionDefinition]
public sealed class EmailsCollection : ICollectionFixture<EmailsTestHost>;
