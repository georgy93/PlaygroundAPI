namespace Playground.IntegrationTests;

using API;
using Application.Common.Notifications;
using Configuration;
using Domain.Entities.Aggregates.BuyerAggregate;
using Domain.Entities.Aggregates.OrderAggregate;
using Domain.Events;
using Domain.ValueObjects;
using Infrastructure.Identity.Models;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.ServerSentEvents;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

[Collection<NotificationsCollection>]
public class NotificationsTests(TestHost host) : IntegrationTest(host)
{
    [Fact]
    public async Task Streaming_Notifications_Requires_A_Signed_In_User()
    {
        // Act
        using var response = await TestClient.GetAsync(ApiRoutes.Notifications.Stream, HttpCompletionOption.ResponseHeadersRead, TestCancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_Change_To_An_Order_Is_Pushed_To_Its_Buyer_Only()
    {
        // Arrange
        var buyerEmail = NewEmail();
        var otherEmail = NewEmail();

        await using var buyer = await OpenStreamAsync(await RegisterAsync(buyerEmail));
        await using var other = await OpenStreamAsync(await RegisterAsync(otherEmail));

        Assert.Equal("text/event-stream", buyer.Response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("connected", (await buyer.NextAsync()).EventType);
        Assert.Equal("connected", (await other.NextAsync()).EventType);

        var buyerOrder = NewOrder(1, buyerEmail);
        buyerOrder.SetAwaitingValidationStatus();

        var otherOrder = NewOrder(2, otherEmail.ToUpperInvariant());
        otherOrder.SetCancelledStatus();

        // Act
        await PublishAsync(new OrderChangedDomainEvent(buyerOrder));
        await PublishAsync(new OrderChangedDomainEvent(otherOrder));

        // Assert
        var buyerEvent = await buyer.NextAsync();

        Assert.Equal(OrderChangedNotification.Type, buyerEvent.EventType);
        Assert.Equal(OrderStatus.AwaitingValidation.Name, Deserialize(buyerEvent).Status);

        // The other user's first notification is about their own order, not the buyer's.
        var otherEvent = await other.NextAsync();

        Assert.Equal(OrderStatus.Cancelled.Name, Deserialize(otherEvent).Status);
    }

    private static string NewEmail() => $"sse{Guid.NewGuid():N}@integration.com";

    private static OrderChangedNotification Deserialize(SseItem<string> item) =>
        JsonSerializer.Deserialize<OrderChangedNotification>(item.Data, JsonSerializerOptions.Web);

    private static Order NewOrder(long id, string buyerEmail)
    {
        var address = new Address("1 Main Street", "Sofia", "Sofia", "Bulgaria", "1000");
        var paymentMethod = new PaymentMethod(CardType.Visa, "", "4111111111111111", "123", "John Smith", DateTime.UtcNow.AddYears(1), TimeProvider.System);

        return Order.New(new SnowflakeId(id), TimeProvider.System, address, address, 1, new FullName("John", "Adam", "Smith"), "john", buyerEmail, paymentMethod);
    }

    private async Task PublishAsync(INotification domainEvent)
    {
        using var scope = WebApplicationFactory.Services.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IPublisher>().Publish(domainEvent, TestCancellationToken);
    }

    private async Task<string> RegisterAsync(string email)
    {
        var response = await TestClient.PostAsJsonAsync(ApiRoutes.Identity.Register, new UserRegistrationRequest { Email = email, Password = "somePassword1234!" }, TestCancellationToken);

        return (await response.Content.ReadAsAsync<AuthSuccessResponse>(TestCancellationToken)).Token;
    }

    private async Task<EventStream> OpenStreamAsync(string accessToken)
    {
        var client = WebApplicationFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.GetAsync(ApiRoutes.Notifications.Stream, HttpCompletionOption.ResponseHeadersRead, TestCancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var events = SseParser.Create(await response.Content.ReadAsStreamAsync(TestCancellationToken)).EnumerateAsync(TestCancellationToken).GetAsyncEnumerator(TestCancellationToken);

        return new EventStream(client, response, events);
    }

    private sealed class EventStream(HttpClient client, HttpResponseMessage response, IAsyncEnumerator<SseItem<string>> events) : IAsyncDisposable
    {
        private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(10);

        public HttpResponseMessage Response => response;

        public async Task<SseItem<string>> NextAsync()
        {
            Assert.True(await events.MoveNextAsync().AsTask().WaitAsync(ReadTimeout));

            return events.Current;
        }

        public async ValueTask DisposeAsync()
        {
            response.Dispose();
            client.Dispose();

            await events.DisposeAsync();
        }
    }
}
