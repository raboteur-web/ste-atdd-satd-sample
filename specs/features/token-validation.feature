# The human writes and approves this file. The agent must not change it.
Feature: Token validation
  The system accepts a request only with a valid token.

  Scenario: AC-10 Accept a valid token
    Given the token is valid
    When the user sends a request
    Then the system accepts the request

  @critical
  Scenario: AC-11 Reject a request without a token
    Given the user has no token
    When the user sends a request
    Then the system rejects the request

  @critical
  Scenario: AC-12 Reject an expired token
    Given the token is expired
    When the user sends a request
    Then the system rejects the request
    And the system writes an error in the log

  Scenario: AC-13 Issue a token for 15 minutes
    When the user asks for a token
    Then the system returns a token to the user
    And the token expires after 15 minutes
