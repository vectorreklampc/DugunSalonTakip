using System.Text;
using DugunSalonTakip.Operator;

// Turkish letters, whatever the code page of the window.
Console.OutputEncoding = Encoding.UTF8;

return await OperatorHost.RunAsync(
    args,
    Environment.GetEnvironmentVariable("ConnectionStrings__Database"),
    PasswordPrompt.Read,
    Console.Out,
    TimeProvider.System);
