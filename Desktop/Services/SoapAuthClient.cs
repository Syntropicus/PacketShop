using System;
using System.ServiceModel;
using System.Threading.Tasks;
using SoapService;
using SoapService.Contracts;

namespace Desktop.Services;

public sealed class SoapAuthClient(string endpointUrl)
{
    private readonly string _endpointUrl = !string.IsNullOrWhiteSpace(endpointUrl)
        ? endpointUrl
        : throw new ArgumentException("La URL del servicio SOAP no puede estar vacía.", nameof(endpointUrl));

    public async Task<LoginResult> LoginAsync(string email, string password)
    {
        var binding = new BasicHttpBinding();
        var endpoint = new EndpointAddress(_endpointUrl);

        var factory = new ChannelFactory<IQueryService>(binding, endpoint);
        IQueryService channel = factory.CreateChannel();

        try
        {
            LoginResult result = await channel.LoginAsync(email, password);
            if (channel is ICommunicationObject commClose)
                commClose.Close();

            return result;
        }
        catch
        {
            if (channel is ICommunicationObject commAbort)
                commAbort.Abort();

            throw;
        }
        finally
        {
            factory.Close();
        }
    }
}