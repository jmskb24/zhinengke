from __future__ import annotations


class AuthorizationPolicy:
    def can_execute(self, subject_roles: set[str], tool_name: str) -> bool:
        if tool_name == "refund.request":
            return bool(subject_roles & {"supervisor", "after_sales"})
        return bool(subject_roles & {"agent", "supervisor", "after_sales"})
