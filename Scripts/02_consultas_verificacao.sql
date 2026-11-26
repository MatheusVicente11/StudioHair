/* =============================================================================
   StudioHair — Consultas de verificação das regras de negócio
   Use após realizar alguns agendamentos pela aplicação.
   ============================================================================= */

USE [StudioHairDb];
GO

/* 1) Agendamentos com término calculado (REGRA 1) e preço preservado (REGRA 3).
      Compare PriceAtBooking/DurationMinutes (reserva) com Price/DurationMinutes atuais do serviço. */
SELECT  a.Id,
        u.Name            AS Cliente,
        s.Name            AS Servico,
        a.AppointmentDate AS Inicio,
        a.EndDate         AS Termino,
        a.DurationMinutes AS DuracaoReservada,
        DATEDIFF(MINUTE, a.AppointmentDate, a.EndDate) AS DuracaoCalculada,
        a.PriceAtBooking  AS ValorReservado,
        s.Price           AS PrecoAtualServico,
        a.Status
FROM dbo.Appointments AS a
JOIN dbo.AspNetUsers  AS u ON u.Id = a.UserId
JOIN dbo.Services     AS s ON s.Id = a.ServiceId
ORDER BY a.AppointmentDate;
GO

/* 2) REGRA 2 — deve retornar ZERO linhas: pares de agendamentos ativos com sobreposição
      (NovoInicio < Existente.Fim AND NovoFim > Existente.Inicio). Cancelados são ignorados. */
SELECT  a.Id AS AgendamentoA, b.Id AS AgendamentoB,
        a.AppointmentDate AS InicioA, a.EndDate AS FimA,
        b.AppointmentDate AS InicioB, b.EndDate AS FimB
FROM dbo.Appointments AS a
JOIN dbo.Appointments AS b
  ON a.Id < b.Id
 AND a.AppointmentDate < b.EndDate
 AND a.EndDate > b.AppointmentDate
WHERE a.Status <> N'Cancelado'
  AND b.Status <> N'Cancelado';
GO

/* 3) Quantidade de agendamentos por status (mesmos indicadores do painel). */
SELECT Status, COUNT(*) AS Quantidade
FROM dbo.Appointments
GROUP BY Status
ORDER BY Status;
GO

/* 4) Usuários e seus perfis (roles). */
SELECT u.Name, u.Email, r.Name AS Perfil
FROM dbo.AspNetUsers AS u
LEFT JOIN dbo.AspNetUserRoles AS ur ON ur.UserId = u.Id
LEFT JOIN dbo.AspNetRoles     AS r  ON r.Id = ur.RoleId
ORDER BY r.Name, u.Name;
GO
