using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;

var keyRing = Directory.CreateTempSubdirectory("expired-key-repro-");

IDataProtector NewProtector(bool disableGeneration) =>
    DataProtectionProvider.Create(keyRing, builder =>
    {
        builder.SetApplicationName("ExpiredKeyRepro");
        if (disableGeneration)
            builder.DisableAutomaticKeyGeneration();
    }).CreateProtector("test-purpose");

var payload = NewProtector(false).Protect("test payload");
var keyFile = keyRing.GetFiles("key-*.xml").Single();

Console.WriteLine($"Before expiration: {NewProtector(true).Unprotect(payload)}");

var key = XDocument.Load(keyFile.FullName);
var now = DateTimeOffset.UtcNow;
key.Root!.Element("creationDate")!.SetValue(now.AddDays(-10));
key.Root.Element("activationDate")!.SetValue(now.AddDays(-10));
key.Root.Element("expirationDate")!.SetValue(now.AddDays(-1));
key.Save(keyFile.FullName);

try
{
    Console.WriteLine($"After expiration: {NewProtector(true).Unprotect(payload)}");
}
catch (Exception ex)
{
    Console.WriteLine(ex);
}
finally
{
    Console.WriteLine($"Key files after test: {keyRing.GetFiles("key-*.xml").Length}");
}