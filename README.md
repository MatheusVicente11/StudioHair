# StudioHair — Sistema de Gerenciamento e Agendamento para Salão de Beleza

Aplicação web em **ASP.NET Core MVC (.NET 10 LTS)** para um salão de beleza especializado em serviços capilares.
Clientes consultam o catálogo, escolhem um serviço e reservam um horário livre; o administrador gerencia serviços,
clientes e todos os agendamentos.

> Projeto acadêmico. Endereço, telefones e e-mails exibidos no site são **demonstrativos**.

---

## 1. Contexto e objetivo

**Contexto:** salões de beleza costumam controlar a agenda por telefone ou mensagens, o que gera conflitos de
horário, esquecimentos e divergência de preços.

**Objetivo do sistema:** permitir que o cliente

- visualize os serviços, preços e durações;
- escolha um serviço e uma data;
- veja **somente os horários realmente disponíveis** (calculados pelo sistema);
- confirme a reserva e acompanhe/cancele em **Meus agendamentos**;

e que o administrador

- cadastre, edite, ative/desative e exclua serviços (respeitando o histórico);
- consulte e filtre todos os agendamentos, confirme, cancele, conclua ou reagende;
- acompanhe indicadores no painel administrativo.

## 2. Tecnologias utilizadas

| Camada | Tecnologia |
|---|---|
| Linguagem | C# 14 |
| Framework | ASP.NET Core MVC + Razor Pages (Identity) — **.NET 10 (net10.0)** |
| ORM | Entity Framework Core 10.0.15 (SQL Server provider) |
| Banco de dados | Microsoft SQL Server (Express ou LocalDB) |
| Autenticação | ASP.NET Core Identity (roles **User** e **Admin**) |
| Interface | Bootstrap 5.3, Bootstrap Icons, HTML5, CSS3, JavaScript, jQuery Validation |

Pacotes NuGet: `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Tools`,
`Microsoft.EntityFrameworkCore.Design` e `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (todos 10.0.15).

## 3. Estrutura do projeto

```
SalaoDeCabelo/
├── StudioHair.sln
├── README.md
├── Scripts/
│   ├── 01_populacao_servicos.sql      ← script SQL de população (entregável)
│   └── 02_consultas_verificacao.sql   ← consultas para conferir as regras
└── StudioHair/
    ├── Program.cs                     ← configuração (EF, Identity, cultura pt-BR, pipeline)
    ├── appsettings.json               ← connection string e horário de funcionamento
    ├── Areas/
    │   ├── Admin/                     ← painel administrativo [Authorize(Roles = "Admin")]
    │   │   ├── Controllers/  (Dashboard, Services, Appointments, Clients)
    │   │   └── Views/
    │   └── Identity/Pages/Account/    ← Login, Cadastro, Logout, Acesso negado, Minha conta
    ├── Configuration/                 ← classes de opções (Salon, AdminUser, Database)
    ├── Controllers/                   ← Home, Services (catálogo), Appointments (cliente)
    ├── Data/                          ← ApplicationDbContext, DbInitializer (seed), projeções
    ├── Infrastructure/                ← roles, formatação pt-BR, binder de decimal, mensagens do Identity
    ├── Migrations/                    ← gerada com Add-Migration (ver seção 6)
    ├── Models/                        ← Service, Appointment, ApplicationUser, enums
    ├── Services/                      ← regras de negócio (agenda, agendamentos, imagens, relógio)
    ├── ViewModels/
    ├── Views/
    └── wwwroot/  (css, js, images, lib)
```

## 4. Pré-requisitos

- Visual Studio Community 2022 (17.14+) ou 2026, com a carga de trabalho **ASP.NET e desenvolvimento Web**
- .NET SDK que compile `net10.0` (SDK 10 ou superior) e o runtime **ASP.NET Core 10**
- SQL Server **LocalDB** (`(localdb)\MSSQLLocalDB`, padrão) ou **Express** (`.\SQLEXPRESS`)

## 5. Configurar a conexão com o SQL Server

A connection string fica em `StudioHair/appsettings.json`. O padrão usa o **SQL Server LocalDB**, instalado junto
com o Visual Studio (não precisa de serviço rodando):

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=StudioHairDb;Trusted_Connection=True;TrustServerCertificate=True"
}
```

Para usar o **SQL Server Express** (serviço "SQL Server (SQLEXPRESS)" iniciado), troque o servidor:

```json
"DefaultConnection": "Server=.\\SQLEXPRESS;Database=StudioHairDb;Trusted_Connection=True;TrustServerCertificate=True"
```

> Erro 26 ("Erro ao Localizar Servidor/Instância Especificado") significa que a instância informada não está
> rodando ou não existe — confira o nome do servidor ou use o LocalDB.

## 6. Migrations (criar o banco)

No Visual Studio, abra **Ferramentas › Gerenciador de Pacotes do NuGet › Console do Gerenciador de Pacotes**
(com o projeto **StudioHair** selecionado) e execute:

```powershell
Add-Migration InitialCreate
Update-Database
```

Pela linha de comando (opcional, requer `dotnet tool install --global dotnet-ef`):

```bash
dotnet ef migrations add InitialCreate --project StudioHair
dotnet ef database update --project StudioHair
```

> A aplicação também aplica migrations pendentes ao iniciar (`Database:ApplyMigrationsOnStartup = true`).

## 7. Administrador inicial (User Secrets — sem senhas no GitHub)

As roles **Admin** e **User** são criadas automaticamente. O administrador inicial é criado a partir de
configurações **fora do repositório**:

**Opção A — User Secrets (recomendado em desenvolvimento).** No Visual Studio, clique com o botão direito no projeto
**StudioHair › Gerenciar Segredos do Usuário** e cole (com seus próprios valores):

```json
{
  "AdminUser": {
    "Name": "Administrador StudioHair",
    "Email": "admin@seu-dominio.com",
    "Password": "UmaSenhaForte123"
  }
}
```

Ou pelo terminal, na pasta `StudioHair`:

```bash
dotnet user-secrets set "AdminUser:Email" "admin@seu-dominio.com"
dotnet user-secrets set "AdminUser:Password" "UmaSenhaForte123"
```

**Opção B — variáveis de ambiente:** `AdminUser__Email` e `AdminUser__Password`.

A senha precisa ter ao menos 8 caracteres, com maiúscula, minúscula e número. Se as credenciais não forem
configuradas, a aplicação inicia normalmente e registra um aviso no log (sem criar o administrador).

## 8. Popular o banco

- **Automático (Seed em C#):** na primeira execução, se a tabela `Services` estiver vazia, os 6 serviços
  demonstrativos são cadastrados (`Data/DemoData.cs`). Desative com `Database:SeedDemoServices = false`.
- **Script SQL:** execute `Scripts/01_populacao_servicos.sql` no SQL Server Management Studio (ou no
  Pesquisador de Objetos do SQL Server do Visual Studio) **depois** do `Update-Database`.
  O script é idempotente (não duplica serviços) e não depende de IDs fixos.

## 9. Executar a aplicação

1. Abra `StudioHair.sln` no Visual Studio.
2. Configure a connection string (seção 5) e os User Secrets do administrador (seção 7).
3. Rode as migrations (seção 6).
4. Pressione **F5** (perfil `https`). O site abre em `https://localhost:7215`.

Pela linha de comando: `dotnet run --project StudioHair --launch-profile https`.

## 10. Acessar a área administrativa

1. Entre com o e-mail/senha configurados nos User Secrets (menu **Entrar**).
2. O administrador é redirecionado ao **Painel admin** (`/admin`), também disponível na navbar.
3. Menus: **Painel**, **Agendamentos**, **Serviços** e **Clientes**.

Usuários sem a role Admin que acessarem `/admin/...` diretamente recebem a página
“Você não possui permissão para acessar esta página.” (bloqueio feito no backend com `[Authorize(Roles = "Admin")]`).

## 11. Regras de negócio implementadas

Todas as regras são aplicadas **no servidor** (`Services/ScheduleService.cs` e `Services/AppointmentService.cs`).
A interface apenas exibe os resultados.

### REGRA 1 — Duração do serviço
- Cada serviço tem `DurationMinutes`. Ao reservar, o servidor calcula `EndDate = AppointmentDate + DurationMinutes`.
- O cliente nunca informa o término. A duração usada é copiada para `Appointment.DurationMinutes`.

### REGRA 2 — Horários sem conflito
- Verificação de sobreposição: `NovoInicio < Existente.Fim && NovoFim > Existente.Inicio`.
- Apenas agendamentos **não cancelados** bloqueiam a agenda (cancelados liberam o horário).
- Agendamentos consecutivos são permitidos (ex.: 14:00–16:00 e 16:00–16:45).
- **Concorrência:** a reserva roda em uma transação com bloqueio exclusivo da agenda (`sp_getapplock`) e
  **revalida tudo no momento da confirmação**. Se dois clientes confirmarem o mesmo horário ao mesmo tempo,
  apenas o primeiro é gravado; o segundo recebe “Este horário não está mais disponível.”.
- `Appointment.RowVersion` (rowversion) protege alterações simultâneas de status (concorrência otimista).

### REGRA 3 — Preço (e duração) preservados
- `PriceAtBooking` e `DurationMinutes` são gravados no momento da reserva, lidos do banco (nunca do formulário).
- Alterações posteriores no serviço valem apenas para novas reservas; telas de agendamento sempre exibem o valor preservado.

### REGRA 4 — Horário de funcionamento
- Centralizado em `appsettings.json` (seção `Salon:OpeningHours`): seg–sex 09:00–18:00, sáb 09:00–16:00, domingo fechado.
- Bloqueia agendamentos fora do expediente, em dias fechados, em **datas/horários passados** e serviços cuja
  **duração completa** ultrapasse o fechamento (ex.: 17:30 + 90 min com fechamento às 18:00).
- Horários oferecidos de 15 em 15 minutos (`Salon:SlotIntervalMinutes`) e até 60 dias à frente.

### Status e cancelamento
- Status: **Pendente** (inicial, configurável), **Confirmado**, **Cancelado**, **Concluído**.
- Transições do administrador: Pendente → Confirmado/Cancelado/Concluído; Confirmado → Cancelado/Concluído.
  Cancelado e Concluído são finais. “Concluído” só é permitido após o início do atendimento.
- O **cliente** pode cancelar o próprio agendamento com **pelo menos 2 horas de antecedência**
  (`Salon:CancellationMinHours`); o administrador pode cancelar a qualquer momento.

### Outras regras
- Serviços **inativos** não aparecem no catálogo e não aceitam novas reservas.
- Serviços com agendamentos vinculados **não podem ser excluídos** (FK `Restrict`) — apenas desativados.
- Somente agendamentos **cancelados** podem ser excluídos pelo administrador; o reagendamento mantém preço e duração.
- Preço > 0 e duração > 0 validados por Data Annotations **e** por *check constraints* no banco.

## 12. Segurança

- Cadastro público cria **exclusivamente** usuários com a role `User` (não existe campo de perfil no formulário).
- `[Authorize]` na área do cliente e `[Authorize(Roles = "Admin")]` em todos os controllers administrativos.
- Agendamentos do cliente são sempre filtrados pelo `UserId` do usuário autenticado (tentativas de acessar
  `/agendamentos/{id}` de outra pessoa retornam 404).
- Tokens antiforgery em todos os formulários POST (`AutoValidateAntiforgeryToken`).
- Senhas com hash pelo Identity, bloqueio após 5 tentativas de login.
- Credenciais do administrador apenas em User Secrets/variáveis de ambiente.
- Upload de imagens validado por extensão, tamanho (2 MB) e assinatura do arquivo.

## 13. Cenários de teste (executados em 26/11/2026)

Testes feitos com a aplicação rodando localmente (Visual Studio 2026, .NET 10, LocalDB), pela interface e por
requisições enviadas diretamente ao servidor (para garantir que as regras não dependem da tela).

| # | Cenário | Como foi testado | Resultado |
|---|---|---|---|
| 1 | Cadastro de usuário | Criar conta (senha fraca → mensagens do Identity em português; senha válida → login automático) | ✅ |
| 2 | Login e logout | Senha errada → “E-mail ou senha inválidos.”; login correto; botão **Sair** | ✅ |
| 3 | Acesso de usuário comum | Cliente vê Serviços, Agendar horário, Meus agendamentos e Minha conta; não vê o Painel admin | ✅ |
| 4 | Bloqueio da área admin | Cliente em `/admin`, `/admin/servicos/novo` e POST em `/admin/agendamentos/1/status` → 403 “Você não possui permissão…” | ✅ |
| 5 | Cadastro/edição de serviços | Validações (nome duplicado, preço 0, duração 0, imagem fora da galeria) e cadastro/edição válidos | ✅ |
| 6 | Agendamento | Coloração 27/11 14:00 → “Agendamento realizado com sucesso!” e reserva em Meus agendamentos | ✅ |
| 7 | Cálculo da duração | Coloração (120 min) às 14:00 → término 16:00; Escova (45 min) às 16:00 → 16:45 | ✅ |
| 8 | Bloqueio de sobreposição | 13:30–15:45 indisponíveis para Escova; POST direto às 15:00/14:30 recusado; 2 reservas simultâneas do mesmo horário → só 1 gravada | ✅ |
| 9 | Consecutivos sem conflito | Escova 16:00 aceita logo após Coloração 14:00–16:00 | ✅ |
| 10 | Preço preservado | Coloração alterada de R$ 180 / 120 min para R$ 200 / 150 min → reserva antiga manteve R$ 180 / 14:00–16:00; nova reserva usou R$ 200 / 10:00–12:30 | ✅ |
| 11 | Fora do expediente | Progressiva 15:15 (terminaria 18:15), Hidratação sábado 15:30 (16:30), 08:00 e 10:07 recusados | ✅ |
| 12 | Data passada | 20/11/2026 → “Não é possível agendar em uma data passada.” | ✅ |
| 13 | Cancelamento | Cliente cancela com ≥ 2h; com < 2h é bloqueado; admin cancela a qualquer momento | ✅ |
| 14 | Cancelado libera horário | Após cancelar o Corte de 10:00, o horário voltou a aparecer como disponível | ✅ |
| 15 | Proteção entre usuários | Cliente B em `/agendamentos/1` (do cliente A) e POST de cancelamento → 404 | ✅ |

Testes adicionais: adulteração do formulário (preço, término, status e UserId enviados pelo navegador são
ignorados), campo extra “Role=Admin” no cadastro (ignorado), POST sem token antiforgery (400), serviço desativado
(some do catálogo e recusa reservas), exclusão de serviço com histórico (bloqueada), transições de status inválidas,
reagendamento com conflito (recusado) e busca/filtros do catálogo e do painel.

`Scripts/02_consultas_verificacao.sql` contém consultas para conferir no banco as regras 1, 2 e 3.

## 14. Imagens

As ilustrações dos serviços, do banner e do ambiente estão em `wwwroot/images` (arquivos SVG próprios, sem
dependência de internet). O administrador pode trocar a imagem de cada serviço escolhendo outra da galeria ou
enviando um arquivo JPG/PNG/WEBP (salvo em `wwwroot/images/uploads`).
