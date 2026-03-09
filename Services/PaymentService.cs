using Iyzipay;
using Iyzipay.Model;
using Iyzipay.Request;

namespace OtoparkYonetim.Services
{
    public interface IPaymentService
    {
        Task<CheckoutFormInitialize> InitializeCheckout(string otoparkId, string userIdx, decimal amount, string email);
    }

    public class PaymentService : IPaymentService
    {
        private readonly Options _options;

        public PaymentService(Options options)
        {
            _options = options;
        }

        public async Task<CheckoutFormInitialize> InitializeCheckout(string otoparkId, string userIdx, decimal amount, string email)
        {
            CreateCheckoutFormInitializeRequest request = new CreateCheckoutFormInitializeRequest();
            request.Locale = Locale.TR.ToString();
            request.ConversationId = "123456789"; 
            request.Price = amount.ToString("F2");
            request.PaidPrice = amount.ToString("F2");
            request.Currency = Currency.TRY.ToString();
            request.BasketId = "B67832";
            request.PaymentGroup = PaymentGroup.PRODUCT.ToString();
            request.CallbackUrl = "https://yourdomain.com/Payment/Callback";

            List<BasketItem> basketItems = new List<BasketItem>();
            BasketItem basketItem = new BasketItem();
            basketItem.Id = otoparkId;
            basketItem.Name = "Otopark Rezervasyon";
            basketItem.Category1 = "Hizmet";
            basketItem.ItemType = BasketItemType.VIRTUAL.ToString();
            basketItem.Price = amount.ToString("F2");
            basketItems.Add(basketItem);
            request.BasketItems = basketItems;

            Buyer buyer = new Buyer();
            buyer.Id = userIdx;
            buyer.Name = "Musteri"; 
            buyer.Surname = "Musteri";
            buyer.Email = email;
            buyer.IdentityNumber = "11111111111";
            buyer.RegistrationAddress = "Adres";
            buyer.City = "Istanbul";
            buyer.Country = "Turkey";
            request.Buyer = buyer;

            Address billingAddress = new Address();
            billingAddress.ContactName = "Musteri Musteri";
            billingAddress.City = "Istanbul";
            billingAddress.Country = "Turkey";
            billingAddress.Description = "Adres";
            request.BillingAddress = billingAddress;

            return await CheckoutFormInitialize.Create(request, _options);
        }
    }
}
