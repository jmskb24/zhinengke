from __future__ import annotations

import secrets
from dataclasses import dataclass, field


@dataclass
class DemoAccounts:
    """Process-local identities for exercising customer isolation in the demo API."""

    passwords: dict[str, str] = field(default_factory=lambda: {"shopper_a": "Demo123!", "shopper_b": "Demo123!"})
    tokens: dict[str, str] = field(default_factory=dict)

    def login(self, username: str, password: str) -> str | None:
        expected = self.passwords.get(username)
        if expected is None or not secrets.compare_digest(password, expected):
            return None
        token = secrets.token_urlsafe(32)
        self.tokens[token] = username
        return token

    def resolve(self, authorization: str | None) -> str | None:
        token = authorization.removeprefix("Bearer ").strip() if authorization else ""
        return self.tokens.get(token)
