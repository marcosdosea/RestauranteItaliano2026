using System.Globalization;
using Core;
using Core.Service;
using Mapster;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.UI.Services;
using RestauranteWeb.Filter;
using RestauranteWeb.Helpers;
using Service;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using RestauranteWeb.Areas.Identity.Data;

namespace RestauranteWeb
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews(options =>
            {
                // Erros que escapam dos controllers vão para a tela de erro com uma mensagem clara
                options.Filters.Add<CustomExceptionFilter>();

                // Mensagens de validação geradas pelo próprio ASP.NET (ex.: número inválido) em português
                var mensagens = options.ModelBindingMessageProvider;
                mensagens.SetValueMustBeANumberAccessor(campo => $"O campo {campo} deve ser um número, com vírgula nos centavos (ex.: 29,90).");
                mensagens.SetValueMustNotBeNullAccessor(campo => $"O campo {campo} é de preenchimento obrigatório.");
                mensagens.SetValueIsInvalidAccessor(valor => $"O valor '{valor}' é inválido.");
                mensagens.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"O valor '{valor}' não é válido para o campo {campo}.");
                mensagens.SetMissingBindRequiredValueAccessor(campo => $"O campo {campo} é de preenchimento obrigatório.");
                mensagens.SetMissingKeyOrValueAccessor(() => "Um valor é obrigatório.");
                mensagens.SetMissingRequestBodyRequiredValueAccessor(() => "O corpo da requisição é obrigatório.");
                mensagens.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"O valor '{valor}' é inválido.");
                mensagens.SetNonPropertyUnknownValueIsInvalidAccessor(() => "O valor informado é inválido.");
                mensagens.SetNonPropertyValueMustBeANumberAccessor(() => "O campo deve ser um número.");
                mensagens.SetUnknownValueIsInvalidAccessor(campo => $"O valor informado para o campo {campo} é inválido.");
            });

            var connectionString = builder.Configuration.GetConnectionString("RestauranteConnection") 
                ?? throw new InvalidOperationException("Conexão com o banco de dados não foi possível. Favor entrar em contato com o Administrador.");

            builder.Services.AddDbContext<RestauranteContext>(options =>
                options.UseMySQL(connectionString));

            builder.Services.AddDbContext<IdentityContext>(options =>
                options.UseMySQL(builder.Configuration.GetConnectionString("RestauranteConnection") ?? throw new InvalidOperationException("Conexão com o banco de dados não foi possível. Favor entrar em contato com o Administrador.")));

            builder.Services.AddDefaultIdentity<UsuarioIdentity>(options =>
            {
                //SignIn settings
                options.SignIn.RequireConfirmedEmail = true;
                options.SignIn.RequireConfirmedAccount = true;

                //Password settings
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequiredLength = 6;

                //Default User settings
                options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
                options.User.RequireUniqueEmail = true;

                //Default lockout settings
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;
            })
                .AddRoles<IdentityRole>()
                .AddErrorDescriber<IdentityErrorDescriberPtBr>()
                .AddEntityFrameworkStores<IdentityContext>();

            // Serviços de aplicação
            builder.Services.AddTransient<ITipoRestauranteService, TipoRestauranteService>();
            builder.Services.AddTransient<ITipoFuncionario, TipoFuncionarioService>();
            builder.Services.AddTransient<IGrupoCardapioService, GrupoCardapioService>();
            builder.Services.AddTransient<IFormaPagamentoService, FormaPagamentoService>();
            builder.Services.AddTransient<IItemCardapioService, ItemCardapioService>();
            builder.Services.AddTransient<IRestauranteService, RestauranteService>();
            builder.Services.AddTransient<IResumoService, ResumoService>();
            builder.Services.AddTransient<IAtendimentoService, AtendimentoService>();
            builder.Services.AddTransient<IPedidoService, PedidoService>();
            builder.Services.AddTransient<IMesaService, MesaService>();
            builder.Services.AddTransient<IFuncionarioService, FuncionarioService>();
            builder.Services.AddTransient<IPagamentoService, PagamentoService>();

            // Envio de e-mail (recibo do pagamento), como no projeto Biblioteca do professor
            builder.Services.AddTransient<IEmailSender, EmailSender>();

            // Configuração do Mapster
            builder.Services.AddMapster();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            // Cultura brasileira: preço com vírgula (29,90) e moeda em R$
            var culturaBrasil = new CultureInfo("pt-BR");
            app.UseRequestLocalization(new RequestLocalizationOptions
            {
                DefaultRequestCulture = new RequestCulture(culturaBrasil),
                SupportedCultures = new List<CultureInfo> { culturaBrasil },
                SupportedUICultures = new List<CultureInfo> { culturaBrasil }
            });

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapRazorPages();

            app.MapStaticAssets().AllowAnonymous();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
