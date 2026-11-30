# Demo only: this scenario breaks the STE rules on purpose.
Feature: Token management
  The system should handle tokens properly.

  Scenario: Handle an expired token
    Given a token that was issued some time ago
    When it is sent by the user
    Then the request is rejected and an error is logged
    And the system should deal with the token quickly and gracefully so that the user experience is not affected in any way
