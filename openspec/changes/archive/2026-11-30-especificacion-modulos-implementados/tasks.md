# Tareas

## 1. Gestión de beneficiarios

- [x] 1.1 Módulo `beneficiary-management` — RF-01, RF-02 y RF-13: documentar alta, rechazo de DNI activo y auditoría; implementación `Proyecto/Modules/Beneficiarios/Services/BeneficiarioService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::BeneficiarioService_RejectsActiveDuplicateAndAuditsSuccessfulRegistration`.
- [x] 1.2 Módulo `beneficiary-management` — RF-03, RF-04 y RF-13: documentar modificación e inactivación auditadas; implementación `Proyecto/Modules/Beneficiarios/Services/BeneficiarioService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::BeneficiarioService_UpdatesAndAuditsModification` y `BeneficiarioService_InactivatesWithReasonAndAuditsHistory`.

## 2. Duplicados y alertas

- [x] 2.1 Módulo `duplicate-detection` — RF-02: documentar detección de DNI activo, índice y caché; implementación `Proyecto/Modules/Duplicados/Services/DuplicateDetectionService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::DuplicateAndReportServicesUseActiveBeneficiaries` y `DuplicateDetection_WithConfiguredBeneficiaryCount_UsesIndexAndCache`.
- [x] 2.2 Módulo `duplicate-detection` — RF-05: documentar persistencia de resolución de alertas; implementación `Proyecto/Modules/Duplicados/Services/AlertasDuplicadosService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::AlertasDuplicadosService_StoresResolverAndResolutionTime`.

## 3. Acceso por roles y comité

- [x] 3.1 Módulo `role-based-access` — RF-12: documentar alcance de dirigentes y acceso de personal municipal; implementación `Proyecto/Modules/Autenticacion/ComiteAccessHandler.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::CommitteeAuthorizationRestrictsLeadersAndAllowsMunicipalStaff`.
- [x] 3.2 Módulo `role-based-access` — RF-12: documentar restricción de controladores por rol y comité; implementación `Proyecto/Controllers/ComitesController.cs` y `Proyecto/Controllers/ReportesController.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::ComitesController_AllowsOnlyPersonalSubGerenciaRole` y `ReportesController_RestrictsLeaderCoverageToAssignedCommittee`.

## 4. Revalidación periódica

- [x] 4.1 Módulo `periodic-revalidation` — RF-06: documentar cálculo y consulta de pendientes; implementación `Proyecto/Modules/Revalidacion/Services/RevalidacionService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::RevalidationService_ReturnsOnlyPendingRecords` y `RevalidationService_CalculatesPendingFromBeneficiaryAge`.
- [x] 4.2 Módulo `periodic-revalidation` — RF-04 y RF-06: documentar periodo de gracia, inactivación y registro de resultado; implementación `Proyecto/Modules/Revalidacion/Services/RevalidacionService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::RevalidationService_InactivatesOnlyAfterGraceAndAuditsTheReason` y `RevalidationService_RevalidatingRecordsUserAndClearsPending`.

## 5. Notificaciones

- [x] 5.1 Módulo `beneficiary-notifications` — RF-07: documentar prevención de duplicados y límite de 200 por ciclo; implementación `Proyecto/Modules/Notificaciones/Services/NotificacionesService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::NotificationsService_DoesNotDuplicateForAnExistingRevalidation` y `NotificationsService_LimitsCreationToTwoHundredPerCycle`.
- [x] 5.2 Módulo `beneficiary-notifications` — RF-07: documentar reintentos y filtro de comité; implementación `Proyecto/Modules/Notificaciones/Services/NotificacionesService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::NotificationsService_AllowsThreeRetriesAfterInitialFailure` y `NotificationsService_CommitteeFilterHidesOtherCommittees`.

## 6. Cobertura y reportes

- [x] 6.1 Módulo `coverage-reporting` — RF-09: documentar agregados por comité/programa y filtro por comité; implementación `Proyecto/Modules/Reportes/Services/ReportesService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::ReportesService_AggregatesCoverageAndFiltersByCommittee`.
- [ ] 6.2 Módulo `coverage-reporting` — RF-08 y RF-09: completar visualización geográfica y exportaciones Excel/PDF solo si se implementan; implementación actual `Proyecto/Modules/Reportes/Services/ReportesService.cs`; xUnit pendiente porque no hay prueba ni implementación de mapa o exportaciones Excel/PDF.

## 7. Importación histórica

- [x] 7.1 Módulo `historical-data-staging` — RF-10: documentar validación de filas CSV, errores y normalización de encabezados; implementación `Proyecto/Modules/Staging/Services/StagingService.cs` y `Proyecto/Modules/Staging/Services/ImportacionCsvParser.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::NotificationAndStagingServicesCreateDraftAndReportInvalidRows`, `ImportStaging_AcceptsUtf8BomAndTrimmedCaseAccentInsensitiveHeaders` y `ImportStaging_CommitteeLookupIgnoresCaseAccentsAndOuterSpaces`.
- [x] 7.2 Módulo `historical-data-staging` — RF-10: documentar aprobación transaccional, idempotencia, DNI repetido y límite de 500; implementación `Proyecto/Modules/Staging/Services/StagingService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::ImportStaging_ImportsOnlyValidRowsAndIsIdempotent`, `ImportStaging_RechecksActiveDniAndRollsBackTheWholeBatch`, `ImportStaging_RejectsMoreThan500ValidRowsAtomically` e `ImportStaging_MarksRepeatedDniRowsAsInvalid`.
- [x] 7.3 Módulo `historical-data-staging` — RF-10: documentar descarte y consultas posteriores de importados; implementación `Proyecto/Modules/Staging/Services/StagingService.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::ImportStaging_DiscardRemovesRowsWithoutAddingBeneficiaries` y `ImportStaging_ApprovedBeneficiariesAreQueryableFromANewContext`.

## 8. Registro offline

- [x] 8.1 Módulo `offline-beneficiary-registration` — RF-14: documentar idempotencia del endpoint por usuario y clave local; implementación `Proyecto/Controllers/BeneficiariosApiController.cs` y `Proyecto/Data/AppDbContext.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::BeneficiariosApi_PostRequiresSessionRejectsDuplicatesAndIsIdempotent`.
- [ ] 8.2 Módulo `offline-beneficiary-registration` — RF-14 y RNF-05: completar pruebas xUnit del almacenamiento IndexedDB, sincronización, límite por ejecución y conservación de cola ante errores; implementación cliente `Proyecto/wwwroot/js/site.js` y `Proyecto/wwwroot/sw.js`; prueba xUnit pendiente (la prueba actual solo comprueba recursos PWA).

## 9. Gestión de comités

- [x] 9.1 Módulo `committee-management` — RF-12: documentar unicidad del nombre y restricción de rol; implementación `Proyecto/Controllers/ComitesController.cs` y `Proyecto/Data/AppDbContext.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::Comite_RejectsDuplicateName` y `ComitesController_AllowsOnlyPersonalSubGerenciaRole`.
- [ ] 9.2 Módulo `committee-management` — RF-12: completar pruebas xUnit de creación, edición, desactivación y comité inexistente; implementación `Proyecto/Controllers/ComitesController.cs`; xUnit pendiente para esos flujos de controlador.

## 10. Cuentas de dirigentes

- [x] 10.1 Módulo `leader-accounts` — RF-11 y RF-12: documentar creación, comité, rol y contraseña temporal con cambio obligatorio; implementación `Proyecto/Modules/Autenticacion/Services/DirigenteAccountService.cs` y `Proyecto/Controllers/AccountController.cs`; xUnit `Proyecto.Tests/AccountControllerTests.cs::Login_WithNewDirigenteTemporaryPassword_SucceedsAndRequiresPasswordChange`.
- [ ] 10.2 Módulo `leader-accounts` — RF-11 y RF-12: completar pruebas xUnit de restablecimiento y desactivación de cuenta; implementación `Proyecto/Modules/Autenticacion/Services/DirigenteAccountService.cs`; xUnit pendiente para ambos flujos.

## 11. Autenticación

- [x] 11.1 Módulo `authentication` — RF-11 y RNF-04: documentar login con usuario/correo y mensajes de error por causa; implementación `Proyecto/Controllers/AccountController.cs`; xUnit `Proyecto.Tests/AccountControllerTests.cs::Login_AcceptsUsernameOrEmail`, `Login_UsesSameGenericMessageForUnknownUserAndWrongPassword`, `Login_RejectsInactiveAccountWithSpecificMessage`, `Login_ShowsLockedOutMessageForLockedUser` y `Login_ShowsNotAllowedMessageForUnconfirmedEmail`.
- [ ] 11.2 Módulo `authentication` — RF-11 y RNF-04: verificar con xUnit el bloqueo exactamente después de cinco fallos y los flujos de cambio/cierre de contraseña; implementación `Proyecto/Controllers/AccountController.cs` y `Proyecto/Modules/Autenticacion/Filters/AccountStateFilter.cs`; xUnit pendiente (la fixture configura tres intentos y no prueba el umbral cinco).

## 12. API de beneficiarios

- [x] 12.1 Módulo `beneficiary-api` — RF-01, RF-03, RF-04, RF-11 y RF-12: documentar alta, conflicto por DNI, sesión y reintento idempotente; implementación `Proyecto/Controllers/BeneficiariosApiController.cs`; xUnit `Proyecto.Tests/DomainServicesTests.cs::BeneficiariosApi_PostRequiresSessionRejectsDuplicatesAndIsIdempotent`.
- [ ] 12.2 Módulo `beneficiary-api` — RF-01, RF-03, RF-04, RF-11 y RF-12: completar pruebas de integración de respuestas `200`, `204`, `400`, `403` y `404`, y validar cómo se trata `dto.Id`; implementación `Proyecto/Controllers/BeneficiariosApiController.cs` y `Proyecto/Modules/Beneficiarios/Models/BeneficiarioDto.cs`; xUnit pendiente para esos estados y para demostrar que el Id cliente no se ignora.

## 13. Inicio público

- [x] 13.1 Módulo `public-home` — RNF-04: documentar inicio anónimo sin cifras ni consultas de resumen; implementación `Proyecto/Controllers/HomeController.cs`; xUnit `Proyecto.Tests/HomeControllerTests.cs::Index_AnonymousDoesNotCallReportsOrLoadSummaryData`.

## 14. Verificación documental

- [ ] 14.1 Módulo transversal — RF-01 a RF-14 y RNF-01 a RNF-09: crear `docs/sdd/trazabilidad.md` con requisito, especificación, archivo, prueba xUnit y captura; verificar las rutas existentes y escribir `pendiente` para evidencia ausente.
- [ ] 14.2 Módulo transversal — RF-01 a RF-14 y RNF-01 a RNF-09: crear `docs/sdd/solid-y-patrones.md` con principios y patrones demostrables, clase/archivo reales y justificación; verificar cada referencia contra el código.
- [x] 14.3 Módulo transversal — RF-01 a RF-14 y RNF-01 a RNF-09: validar artefactos OpenSpec con `openspec validate --all --strict`; completado sin errores (9/9).
- [ ] 14.4 Módulo transversal — RF-01 a RF-14 y RNF-01 a RNF-09: ejecutar `dotnet build` y `dotnet test` tras inspeccionar y detener procesos `Proyecto/dotnet` existentes; verificar salida exitosa de ambos comandos. No ejecutar `dotnet run`.
