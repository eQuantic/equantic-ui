#!/usr/bin/env python3
"""Create an issue on the board whole, or not at all.

    python3 scripts/new-issue.py --type Task --parent 160 --points 5 --title 'What it delivers' --body-file body.md
    python3 scripts/new-issue.py --type Epic --priority High --title 'What it is for' --body-file body.md

The plan (scripts/roadmap.py) counts an issue by its type, the epic above it and its points, and gives an
epic's lane its part of the pace by the epic's priority. An issue created without them is invisible to
the plan, or costs a guess, until someone notices, so this refuses to create one without them: a type;
for an epic, its priority; for every other issue, a parent that is open and under an epic, and points,
one of 1, 2, 3, 5, 8 or 13 (bigger is a feature or a story created with `--split`, which carries
no points of its own, and its slices, created next with it as their parent). It creates the
issue with its type, parent, milestone, assignee and priority in one request, puts it on Project 11 with
its points and status, then reads it back and fails naming whatever did not land. The board's own
workflow adds every new issue too, and when GitHub refuses the script's add because both ran at the
same moment, the add is made again a few seconds later and answers the item the workflow made.

The body is read from a file, or from standard input with `-`, and every value reaches GitHub as a
GraphQL variable, never through a shell. The issue is assigned to the account that runs this, unless
`--assignee` names another. A session's hook (.claude/hooks/issues-are-born-whole.py) refuses the other
ways of creating an issue. Needs gh, logged in with the project scope.
"""
from __future__ import annotations

import argparse
import sys
import time
from pathlib import Path

import roadmap_board as board
from roadmap_model import PRIORITIES, TYPES, lacks

STATUSES = ("Backlog", "Ready", "In progress")
# How far up the tree an epic is looked for: epic, feature, story, task.
DEPTH = 4
# What GitHub answers an add of the issue when the board's own workflow adds it at the same moment, and
# how many times the add is made, three seconds apart, before the script reports it.
ALREADY_ON_THE_BOARD = "Content already exists in this project"
ADD_TRIES = 3


def refuse(reasons: list):
    print("An issue is created whole, and this one would lack:", file=sys.stderr)
    for reason in reasons:
        print(f"  - {reason}", file=sys.stderr)
    sys.exit(2)


def chain(number: int) -> dict:
    """The parent and, above it, the ancestors an epic is looked for among."""
    parent = "parent { number issueType { name } " * (DEPTH - 1) + "}" * (DEPTH - 1)
    try:
        found = board.gql(f"""query($o: String!, $r: String!, $n: Int!) {{ repository(owner: $o, name: $r) {{
            issue(number: $n) {{ id number state issueType {{ name }} {parent} }} }} }}""",
                          o=board.OWNER, r=board.REPO, n=number)
    except SystemExit as refused:
        # GitHub answers a number it does not know with NOT_FOUND, which the caller words as a refusal;
        # any other failure (the network, the token, the rate limit) is not an answer about the parent.
        if "NOT_FOUND" in str(refused.code):
            return None
        raise
    return found["repository"]["issue"]


def under_an_epic(issue: dict) -> bool:
    node = issue
    while node:
        if (node.get("issueType") or {}).get("name") == "Epic":
            return True
        node = node.get("parent")
    return False


def main():
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("--type", required=True, choices=TYPES)
    parser.add_argument("--title", required=True)
    parser.add_argument("--body-file", required=True, help="the body in Markdown, or - for standard input")
    parser.add_argument("--parent", type=int, help="the issue it is a sub-issue of (every type but Epic)")
    parser.add_argument("--points", type=int, help="1, 2, 3, 5, 8 or 13 (every type but Epic)")
    parser.add_argument("--split", action="store_true",
                        help="a Feature or User Story bigger than 13, created to be split: no points of its own")
    parser.add_argument("--priority", choices=PRIORITIES, help="an epic's part of the pace (required for Epic)")
    parser.add_argument("--milestone", help="an open milestone's title")
    parser.add_argument("--status", choices=STATUSES, default="Backlog")
    parser.add_argument("--assignee", help="a login; the account that runs this when omitted")
    args = parser.parse_args()

    missing = lacks(args.type, args.parent, args.points, args.priority, args.split)
    if args.type == "Epic" and (args.parent or args.points):
        missing.append("nothing above it and no points: an epic is a lane, and its points are its sub-issues'")
    if missing:
        refuse(missing)
    try:
        body = sys.stdin.read() if args.body_file == "-" else Path(args.body_file).read_text(encoding="utf-8")
    except OSError as unread:
        refuse([f"a body file that can be read ({unread.strerror}: {args.body_file})"])
    if not args.title.strip() or not body.strip():
        refuse(["a title and a body"])

    meta = board.gql(board.META, owner=board.OWNER, repo=board.REPO, number=board.PROJECT)
    project = meta["organization"]["projectV2"]
    if args.status not in {o["name"] for o in project["field"]["options"]}:
        refuse([f"a status the board has ({args.status} is not one of its options)"])
    context = board.gql("""query($o: String!, $r: String!, $login: String!, $me: Boolean!) {
        viewer @include(if: $me) { id login }
        user(login: $login) @skip(if: $me) { id login }
        repository(owner: $o, name: $r) { id milestones(first: 50, states: OPEN) { nodes { id title } }
          issueTypes(first: 20) { nodes { id name } } }
        organization(login: $o) {
          issueFields(first: 20) { nodes { ... on IssueFieldSingleSelect { id name options { id name } } } } } }""",
                        o=board.OWNER, r=board.REPO, login=args.assignee or "", me=not args.assignee)
    assignee = context.get("viewer") or context.get("user")
    if not assignee:
        refuse([f"an assignee GitHub knows ({args.assignee})"])

    reasons = []
    parent = None
    if args.parent:
        parent = chain(args.parent)
        if not parent:
            reasons.append(f"a parent that exists (#{args.parent} does not)")
        elif parent["state"] != "OPEN":
            reasons.append(f"an open parent (#{args.parent} is closed)")
        elif not under_an_epic(parent):
            reasons.append(f"an epic above it (#{args.parent} is under none, so the plan would hold it in no lane)")
    milestone = None
    if args.milestone:
        milestone = next((m["id"] for m in context["repository"]["milestones"]["nodes"]
                          if m["title"] == args.milestone), None)
        if not milestone:
            reasons.append(f"an open milestone named {args.milestone!r}")
    if reasons:
        refuse(reasons)

    # The repository answers its types to anyone who can open an issue there; the organization
    # answers null for each to an account that is not a member of it (#1493).
    type_id = next((t["id"] for t in context["repository"]["issueTypes"]["nodes"] if t and t.get("name") == args.type), None)
    if type_id is None:
        refuse([f"an issue type the repository has ({args.type} is not one of them)"])
    fields = []
    if args.priority:
        priority = next((f for f in context["organization"]["issueFields"]["nodes"] if f and f.get("name") == "Priority"), None)
        option = next((o["id"] for o in (priority or {}).get("options", []) if o["name"] == args.priority), None)
        if option is None:
            refuse([f"a Priority field with the option {args.priority}, which the organization has not"])
        fields.append({"fieldId": priority["id"], "singleSelectOptionId": option})

    # Once: a createIssue that timed out may have created the issue, and a second try would make two (#2325).
    created = board.gql("""mutation($i: CreateIssueInput!) { createIssue(input: $i) { issue { id number url } } }""",
                        tries=1,
                        i={"repositoryId": context["repository"]["id"], "title": args.title, "body": body,
                           "issueTypeId": type_id, "assigneeIds": [assignee["id"]],
                           **({"parentIssueId": parent["id"]} if parent else {}),
                           **({"milestoneId": milestone} if milestone else {}),
                           **({"issueFields": fields} if fields else {})})["createIssue"]["issue"]
    number = created["number"]
    try:
        finish(project, created, args)
    except SystemExit as failed:
        print(f"#{number} {created['url']} was created, but not whole: {failed.code}. Finish it on the board, "
              "or close it as not planned; creating it again makes a second one.", file=sys.stderr)
        sys.exit(1)
    # Read back: an issue that exists without what this promised is the case to catch. GitHub shows a
    # write on a read some seconds later, so a difference is read again before it is reported.
    for _ in range(5):
        wrong = whole(read(number), args, assignee["login"])
        if not wrong:
            break
        time.sleep(3)
    if wrong:
        print(f"#{number} {created['url']} was created, but not whole: " + "; ".join(wrong)
              + ". Set what is missing on the issue and on the board; creating it again makes a second one.",
              file=sys.stderr)
        sys.exit(1)
    print(f"#{number} {created['url']}")


def finish(project: dict, created: dict, args):
    """Puts the created issue on the board with its status and points."""
    item = on_the_board(project, created)
    option = next(o["id"] for o in project["field"]["options"] if o["name"] == args.status)
    board.gql("""mutation($p: ID!, $i: ID!, $f: ID!, $o: String!) { updateProjectV2ItemFieldValue(input: {
        projectId: $p, itemId: $i, fieldId: $f, value: { singleSelectOptionId: $o } }) { projectV2Item { id } } }""",
              p=project["id"], i=item, f=project["field"]["id"], o=option)
    if args.points:
        board.gql("""mutation($p: ID!, $i: ID!, $f: ID!, $n: Float!) { updateProjectV2ItemFieldValue(input: {
            projectId: $p, itemId: $i, fieldId: $f, value: { number: $n } }) { projectV2Item { id } } }""",
                  p=project["id"], i=item, f=project["estimate"]["id"], n=float(args.points))


def on_the_board(project: dict, created: dict) -> str:
    """The created issue's item on the board, which its status and points are set on.

    Adding the issue answers its item at once, where a read of the issue shows the item only some
    seconds later. Adding an issue the board already holds answers the item it has, as
    adding a new one does (measured on #1752), so the add can be made again. The board's own workflow
    adds every new issue too, and when the two adds run at the same moment GitHub refuses one of them
    with ALREADY_ON_THE_BOARD (#1752): the add is then made again a few seconds later, and answers the
    item the workflow made. Any other refusal, or this one every time, ends the script as before."""
    def add() -> str:
        return board.gql("""mutation($p: ID!, $c: ID!) { addProjectV2ItemById(input: { projectId: $p, contentId: $c }) {
            item { id } } }""", p=project["id"], c=created["id"])["addProjectV2ItemById"]["item"]["id"]

    for _ in range(ADD_TRIES - 1):
        try:
            return add()
        except SystemExit as refused:
            if ALREADY_ON_THE_BOARD not in str(refused.code):
                raise
        time.sleep(3)
    return add()


def whole(landed: dict, args, login: str) -> list:
    """What the issue as GitHub shows it differs in from what was asked for."""
    values = {v["field"]["name"]: v["name"] for v in landed["issueFieldValues"]["nodes"] if v and v.get("field")}
    on_board = next((n for n in landed["projectItems"]["nodes"] if (n.get("project") or {}).get("number") == board.PROJECT),
                    {"status": None, "estimate": None})
    wanted = {"type": (args.type, (landed["issueType"] or {}).get("name")),
              "parent": (args.parent, (landed["parent"] or {}).get("number")),
              "milestone": (args.milestone, (landed["milestone"] or {}).get("title")),
              "assignee": (login, next((a["login"] for a in landed["assignees"]["nodes"]), None)),
              "priority": (args.priority, values.get("Priority")),
              "status": (args.status, (on_board["status"] or {}).get("name")),
              "points": (float(args.points) if args.points else None, (on_board["estimate"] or {}).get("number"))}
    return [f"{name}: wanted {want}, it has {has}" for name, (want, has) in wanted.items() if want != has]


def read(number: int) -> dict:
    return board.gql("""query($o: String!, $r: String!, $n: Int!) { repository(owner: $o, name: $r) { issue(number: $n) {
        issueType { name } parent { number } milestone { title } assignees(first: 5) { nodes { login } }
        issueFieldValues(first: 10) { nodes { ... on IssueFieldSingleSelectValue { name field { ... on IssueFieldSingleSelect { name } } } } }
        projectItems(first: 10) { nodes { id project { number }
          status: fieldValueByName(name: "Status") { ... on ProjectV2ItemFieldSingleSelectValue { name } }
          estimate: fieldValueByName(name: "Estimate") { ... on ProjectV2ItemFieldNumberValue { number } } } } } } }""",
                     o=board.OWNER, r=board.REPO, n=number)["repository"]["issue"]


if __name__ == "__main__":
    main()
