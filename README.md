# Encadrer un agent IA : STE, ATDD et SATD en .NET

[![ci](https://github.com/raboteur-web/ste-atdd-satd-sample/actions/workflows/ci.yml/badge.svg)](https://github.com/raboteur-web/ste-atdd-satd-sample/actions/workflows/ci.yml)

Ce dépôt illustre l'article **« Encadrer un agent IA : spécifications STE, ATDD et dette technique auto-déclarée »**, écrit pour le blog [xavierraboteur.com](https://xavierraboteur.com).

Il applique les trois piliers de l'article à un exemple volontairement petit : une API qui **refuse un jeton expiré** (critère d'acceptation AC-12).

| Pilier de l'article | Ce que montre le dépôt |
| --- | --- |
| Des spécifications non ambiguës avec ASD-STE100 | Des scénarios Gherkin en anglais simplifié et un linter STE lancé en CI |
| L'ATDD comme contrat | Des tests d'acceptation xUnit selon le modèle en quatre couches de Dave Farley, plus un verrou de CI sur les spécifications et le DSL |
| Rendre la dette visible avec la SATD | Un scanner Roslyn qui relève la dette déclarée, cherche la dette non déclarée et calcule la part de dette non déclarée |

## Démarrage rapide

Prérequis : le SDK .NET 10 ou plus récent. Le fichier `global.json` accepte un SDK plus récent (`rollForward: latestMajor`), le code cible `net10.0`.

```bash
# 1. Tests d'acceptation (ATDD) et tests des outils
dotnet test

# 2. Linter STE sur les spécifications
dotnet run --project tools/SteLint -- --dictionary ste/dictionary.json specs

# 3. Scanner SATD sur le code
dotnet run --project tools/SatdScan -- --specs specs src tests tools
```

Les trois commandes doivent réussir : ce sont les trois jobs du workflow [`ci`](.github/workflows/ci.yml).

Pour voir les outils échouer, deux démos contiennent volontairement de mauvaises pratiques :

```bash
# Un scénario vague, au passif, avec des mots interdits : 18 remarques
dotnet run --project tools/SteLint -- demo/specs

# Un code plein de raccourcis d'agent : dette non déclarée et marqueurs refusés
dotnet run --project tools/SatdScan -- --specs specs demo/undeclared-debt
```

## Organisation du dépôt

```text
specs/features/token-validation.feature   Scénarios Gherkin en STE (propriété de l'humain)
ste/dictionary.json                       Dictionnaire STE maison, minimal
src/TokenGateway/                         Système testé : une API minimale ASP.NET Core
tests/TokenGateway.AcceptanceTests/
  Scenarios/                              Couche 1 : scénarios exécutables (humain)
  Dsl/                                    Couche 2 : DSL métier (humain)
  Drivers/                                Couche 3 : protocol driver HTTP (agent)
  Traceability/                           Chaque scénario a exactement un test
tests/Guardrails.Tests/                   Tests unitaires du linter et du scanner
tools/Guardrails.Core/                    Code commun : lecteur Gherkin, règles STE, scanner SATD
tools/SteLint/                            Outil console du linter STE
tools/SatdScan/                           Outil console du scanner SATD
demo/                                     Exemples qui échouent, hors CI
AGENTS.md                                 Instructions données à l'agent, en STE
.github/workflows/ci.yml                  Tests, linter STE, scanner SATD
.github/workflows/spec-lock.yml           Verrou des spécifications et du DSL
```

## Trois angles morts du développement agentique

L'article identifie trois angles morts : une entrée ambiguë, l'absence d'oracle et une dette invisible. Chacun correspond à un garde-fou exécutable du dépôt :

| Angle mort | Garde-fou | Où |
| --- | --- | --- |
| L'entrée est ambiguë | Linter STE | `tools/SteLint`, job `ste-lint` |
| Il n'y a pas d'oracle | Tests d'acceptation et traçabilité | `tests/TokenGateway.AcceptanceTests`, job `acceptance-tests` |
| L'agent touche à l'oracle | Verrou des spécifications et du DSL | `.github/workflows/spec-lock.yml` |
| La dette est invisible | Scanner SATD | `tools/SatdScan`, job `satd-scan` |

## Pilier 1 : des spécifications non ambiguës avec STE

Le scénario AC-12 de l'article se trouve tel quel dans [`specs/features/token-validation.feature`](specs/features/token-validation.feature) :

```gherkin
@critical
Scenario: AC-12 Reject an expired token
  Given the token is expired
  When the user sends a request
  Then the system rejects the request
  And the system writes an error in the log
```

Le linter [`SteLint`](tools/Guardrails.Core/Ste/SteLinter.cs) vérifie les règles que l'article qualifie d'automatisables :

| Règle | Contrôle |
| --- | --- |
| `STE-001` | Une phrase compte 20 mots au maximum (valeur `maxWords` du dictionnaire) |
| `STE-002` | Pas de mot interdit, car trop vague : `handle`, `manage`, `process`, `properly`… avec une suggestion |
| `STE-003` | Pas de mot ambigu : `should`, `may`, `some`, `quickly`, `it`… |
| `STE-004` | Pas de voix passive : forme de *be* suivie d'un participe passé (`is rejected`, `was sent`) |
| `STE-005` | Une seule action par étape (`and` dans une étape) |
| `SPEC-001` | Chaque titre de scénario commence par l'identifiant de son critère (`AC-12`) |

Le linter ne fait pas d'analyse grammaticale complète : il applique des heuristiques simples, et le reste relève de la relecture, comme le dit l'article.

### Un dictionnaire maison, pas le dictionnaire ASD-STE100

Le fichier [`ste/dictionary.json`](ste/dictionary.json) est un **dictionnaire minimal écrit pour ce dépôt**. Le dictionnaire officiel ASD-STE100 s'obtient auprès de l'ASD, sous conditions d'utilisation : il n'est pas repris ici (voir la section « Limites » de l'article).

Le dictionnaire illustre aussi le principe « un mot, un sens, une catégorie ». Dans `the token is expired`, *expired* ressemble à un passif. Le dictionnaire le déclare dans `stateAdjectives` : dans ce projet, *expired* est un adjectif d'état et rien d'autre. Le linter l'accepte donc, tandis que `the request is rejected` reste refusé.

## Pilier 2 : l'ATDD comme contrat

### Le modèle en quatre couches de Dave Farley

| Couche | Fichier | Rôle | Propriétaire |
| --- | --- | --- | --- |
| 1. Scénario | [`Scenarios/TokenValidationScenarios.cs`](tests/TokenGateway.AcceptanceTests/Scenarios/TokenValidationScenarios.cs) | Un test par scénario Gherkin, écrit avec les mots du scénario | Humain |
| 2. DSL métier | [`Dsl/TokenGatewayDsl.cs`](tests/TokenGateway.AcceptanceTests/Dsl/TokenGatewayDsl.cs) | `TheTokenIsExpired()`, `TheSystemRejectsTheRequest()`… sans URL ni code HTTP | Humain |
| 3. Protocol driver | [`Drivers/HttpTokenGatewayDriver.cs`](tests/TokenGateway.AcceptanceTests/Drivers/HttpTokenGatewayDriver.cs) | Traduit le DSL en HTTP, avec une horloge et un journal factices | Agent |
| 4. Système testé | [`src/TokenGateway`](src/TokenGateway) | L'API réelle, démarrée en mémoire par `WebApplicationFactory` | Agent |

Le scénario AC-12 en C# se lit comme le Gherkin :

```csharp
[Fact(DisplayName = "AC-12 Reject an expired token")]
[Trait("AC", "AC-12")]
public async Task Reject_an_expired_token()
{
    await Given.TheTokenIsExpired();
    await When.TheUserSendsARequest();
    Then.TheSystemRejectsTheRequest();
    And.TheSystemWritesAnErrorInTheLog();
}
```

Le DSL ne connaît que le contrat [`ITokenGatewayDriver`](tests/TokenGateway.AcceptanceTests/Drivers/ITokenGatewayDriver.cs). On pourrait écrire un autre driver (interface web, file de messages) sans toucher aux couches 1 et 2.

Le test [`SpecificationCoverageTests`](tests/TokenGateway.AcceptanceTests/Traceability/SpecificationCoverageTests.cs) vérifie que chaque scénario du fichier `.feature` a exactement un test `[Trait("AC", ...)]`, et inversement. Sans lui, un scénario pourrait exister sur le papier sans test, et l'agent resterait au vert.

> Ici, les scénarios Gherkin sont la spécification lisible et la couche 1 en est la traduction xUnit, sans dépendance à un outil BDD. Avec Reqnroll, le fichier `.feature` deviendrait directement exécutable ; le découpage en quatre couches resterait le même.

### Le verrou : l'agent ne modifie jamais les spécifications ni le DSL

L'article impose ce verrou à deux endroits.

1. **Dans les instructions de l'agent.** [`AGENTS.md`](AGENTS.md) liste ce que l'agent peut modifier et ce qu'il ne doit pas toucher. Il est rédigé lui aussi en STE.
2. **Dans la CI.** Le workflow [`spec-lock`](.github/workflows/spec-lock.yml) s'exécute sur chaque pull request. Il échoue si la PR modifie l'un de ces chemins sans le label **`spec-approved`** :
   - `specs/` et `ste/` ;
   - `tests/TokenGateway.AcceptanceTests/Scenarios/` et `Dsl/` ;
   - `.github/` et `AGENTS.md`, sinon l'agent pourrait désactiver le verrou lui-même.

Seul un humain qui a relu la modification pose le label. Le job se relance automatiquement quand le label est ajouté ou retiré.

Pour que le verrou tienne vraiment :

- rendez le check `Human approval of specs and DSL` obligatoire dans la protection de la branche `main` ;
- donnez à l'agent un jeton qui ne peut pas poser de label (pas de droit *triage* ni *write* sur les labels) ;
- complétez avec [`.github/CODEOWNERS`](.github/CODEOWNERS) : remplacez l'équipe d'exemple par la vôtre et activez « Require review from Code Owners ». Le label prouve une décision, la revue CODEOWNERS prouve une relecture.

## Pilier 3 : rendre la dette visible avec la SATD

### La dette déclarée

Le format du marqueur reprend celui de l'article. Il est rédigé en STE et relié à un critère d'acceptation :

```csharp
// SATD(type=design, spec=AC-13):
// The token store keeps the tokens in memory.
// Use a shared store when the system runs on more than one instance.
public sealed class InMemoryTokenStore : ITokenStore
```

Le scanner [`SatdScan`](tools/Guardrails.Core/Satd/SatdScanner.cs) applique les règles simples de l'article :

| Règle | Contrôle |
| --- | --- |
| `SATD-001` | Pas de dette sans critère lié : `spec=AC-xx` est obligatoire |
| `SATD-002` | Le critère doit exister dans les scénarios |
| `SATD-003` | Pas de dette sur un critère critique, c'est-à-dire un scénario marqué `@critical` (AC-11 et AC-12 ici) |
| `SATD-004` | Le type est l'un de `design`, `defect`, `test`, `requirement`, `documentation` |
| `SATD-005` | Le marqueur décrit la dette et l'action suivante |

### La dette non déclarée

Le scanner s'appuie sur l'arbre syntaxique Roslyn, et non sur des expressions régulières : un `"TODO"` dans une chaîne de caractères n'est pas un faux positif.

| Règle | Signal |
| --- | --- |
| `UND-001` | `TODO`, `FIXME`, `HACK` ou `XXX` libre dans un commentaire |
| `UND-002` | Test désactivé : `[Fact(Skip = ...)]` ou `[Theory(Skip = ...)]` |
| `UND-003` | `#pragma warning disable` |
| `UND-004` | `catch` vide |
| `UND-005` | `new NotImplementedException()` |

Un signal est **déclaré** quand un marqueur SATD valide se trouve juste au-dessus de lui, ou à l'intérieur (cas d'un `catch` vide). Sinon, il compte comme dette non déclarée et la CI échoue : la PR repart en requalification, comme à l'étape 6 de l'article.

### L'indicateur : la part de dette non déclarée

```text
part de dette non déclarée = dette non déclarée / (dette déclarée + dette non déclarée)
```

Sur la démo [`demo/undeclared-debt/AgentShortcuts.cs`](demo/undeclared-debt/AgentShortcuts.cs) :

```text
Invalid markers (2):
demo/undeclared-debt/AgentShortcuts.cs:25: [SATD-003] 'AC-12' is a critical criterion ('Reject an expired token'). Debt is not accepted on it.
demo/undeclared-debt/AgentShortcuts.cs:29: [SATD-001] Debt without a linked criterion. Add 'spec=AC-xx'.

Undeclared debt (5):
demo/undeclared-debt/AgentShortcuts.cs:7: [UND-001] Free 'TODO' comment. Use a SATD(type=..., spec=AC-xx) marker.
demo/undeclared-debt/AgentShortcuts.cs:10: [UND-003] '#pragma warning disable' hides a warning.
demo/undeclared-debt/AgentShortcuts.cs:17: [UND-004] Empty 'catch': the error disappears.
demo/undeclared-debt/AgentShortcuts.cs:23: [UND-005] 'NotImplementedException': the code is not complete.
demo/undeclared-debt/AgentShortcuts.cs:40: [UND-002] A test is skipped with 'Skip'.

Undeclared debt ratio: 83 % (5 undeclared / 6 detected).
```

Dans GitHub Actions, le scanner ajoute aussi l'indicateur au résumé du job et des annotations sur les lignes concernées de la PR.

Le scanner ne couvre pas les signaux du diff cités par l'article (test supprimé ou affaibli, couverture en baisse, mock ajouté) : ils demandent de comparer deux versions du code et sortent du cadre de ce sample.

## Assembler le tout

Les six étapes de l'article correspondent aux éléments suivants du dépôt :

1. **Spécifier** : l'humain écrit `specs/` en STE, le job `ste-lint` vérifie les règles automatisables.
2. **Valider les tests** : l'humain écrit ou valide `Scenarios/` et `Dsl/` ; la traçabilité garantit un test par scénario.
3. **Implémenter** : l'agent travaille dans `src/` et `Drivers/` jusqu'à ce que `dotnet test` passe.
4. **Verrouiller** : `spec-lock` refuse toute modification de `specs/`, `Scenarios/` ou `Dsl/` sans le label `spec-approved`.
5. **Scanner la dette** : le job `satd-scan` relève la dette déclarée et cherche la dette non déclarée.
6. **Décider** : une dette non déclarée ou un marqueur invalide fait échouer la CI ; sinon, la PR passe en revue humaine puis en fusion.

## Limites

Les limites de l'article s'appliquent au sample :

- Les scénarios et les marqueurs sont en anglais simplifié, faute d'équivalent français de STE.
- Le linter applique des heuristiques : il produit des faux positifs et laisse passer des ambiguïtés. Il ouvre une discussion, il ne remplace pas la relecture.
- Les tests ne voient que les quatre critères écrits. Un critère oublié reste un trou, même avec une CI au vert.
- Le verrou par label suppose que l'agent ne peut pas poser ce label lui-même.

## Licence

Ce dépôt est distribué sous licence [MIT](LICENSE).
