#!/usr/bin/env python3
"""Email a submitted pull-request review (body + inline comments) to the owner.

Run by .github/workflows/review-mail.yml on `pull_request_review: submitted`.
GitHub does not notify you about your own actions, and Claude posts reviews with
your account — so this sends the mail instead.

Settings come from repository secrets (never from the repository files):
  MAIL_SMTP_HOST      default smtp.gmail.com
  MAIL_SMTP_PORT      default 465 (SSL)
  MAIL_USERNAME       SMTP login (e.g. a Gmail address)
  MAIL_APP_PASSWORD   SMTP password (Gmail: an app password, not the account password)
  MAIL_TO             where to send; default MAIL_USERNAME
If MAIL_USERNAME or MAIL_APP_PASSWORD is missing the script prints a notice and exits 0.
"""

import html
import json
import os
import smtplib
import ssl
import sys
import urllib.request
from email.message import EmailMessage


def api(url, token):
    req = urllib.request.Request(url, headers={
        "Authorization": f"Bearer {token}",
        "Accept": "application/vnd.github+json",
        "X-GitHub-Api-Version": "2022-11-28",
    })
    with urllib.request.urlopen(req, timeout=30) as resp:
        return json.loads(resp.read().decode("utf-8"))


def review_comments(repo, pr, review_id, token):
    comments, page = [], 1
    while True:
        batch = api(f"https://api.github.com/repos/{repo}/pulls/{pr}/reviews/{review_id}/comments?per_page=100&page={page}", token)
        comments += batch
        if len(batch) < 100:
            return comments
        page += 1


STATE_KO = {"approved": "승인", "changes_requested": "변경 요청", "commented": "댓글"}


def build(event, comments):
    pr, review = event["pull_request"], event["review"]
    state = STATE_KO.get((review.get("state") or "").lower(), review.get("state") or "")
    subject = f"[코드 리뷰] #{pr['number']} {pr['title']} — {state} {len(comments)}건"
    lines = [
        f"PR: #{pr['number']} {pr['title']}",
        f"리뷰어: {review['user']['login']} · 상태: {state}",
        f"보기: {review['html_url']}",
        "",
        "■ 리뷰 본문",
        (review.get("body") or "(본문 없음)").strip(),
    ]
    if comments:
        lines += ["", f"■ 줄별 댓글 {len(comments)}건"]
        for i, c in enumerate(comments, 1):
            where = f"{c.get('path')}:{c.get('line') or c.get('original_line') or '?'}"
            lines += ["", f"{i}. {where}", (c.get("body") or "").strip(), f"   {c.get('html_url')}"]
    text = "\n".join(lines) + "\n"
    body_html = "<pre style=\"font-family:inherit;white-space:pre-wrap\">" + html.escape(text) + "</pre>"
    return subject, text, body_html


CLAUDE_MARKER = "<!-- claude-review"  # reviews from claude-review.yml; that workflow mails them itself


def main():
    import argparse
    p = argparse.ArgumentParser()
    p.add_argument("--pr", type=int, help="mail this PR's review instead of the triggering event")
    p.add_argument("--review-id", type=int)
    p.add_argument("--skip-claude-reviews", action="store_true",
                   help="skip reviews posted by claude-review.yml (it sends its own mail)")
    args = p.parse_args()

    user = os.environ.get("MAIL_USERNAME")
    password = os.environ.get("MAIL_APP_PASSWORD")
    if not user or not password:
        print("::notice::MAIL_USERNAME / MAIL_APP_PASSWORD secrets are not set — review mail skipped.")
        return 0
    repo = os.environ["GITHUB_REPOSITORY"]
    token = os.environ["GITHUB_TOKEN"]
    if args.pr and args.review_id:
        base = f"https://api.github.com/repos/{repo}/pulls/{args.pr}"
        event = {"pull_request": api(base, token), "review": api(f"{base}/reviews/{args.review_id}", token)}
    else:
        with open(os.environ["GITHUB_EVENT_PATH"], encoding="utf-8") as f:
            event = json.load(f)
    # claude-review.yml posts as a bot and mails its own review; reviews posted from a Claude session
    # carry the same marker but come from the owner's account, so they are still mailed here.
    review = event["review"]
    from_bot = (review.get("user") or {}).get("type") == "Bot"
    if args.skip_claude_reviews and from_bot and CLAUDE_MARKER in (review.get("body") or ""):
        print("Review from claude-review.yml — mailed by that workflow, skipped here.")
        return 0
    comments = review_comments(repo, event["pull_request"]["number"], event["review"]["id"], token)
    subject, text, body_html = build(event, comments)

    msg = EmailMessage()
    msg["Subject"] = subject
    msg["From"] = user
    msg["To"] = os.environ.get("MAIL_TO") or user
    msg.set_content(text)
    msg.add_alternative(body_html, subtype="html")

    host = os.environ.get("MAIL_SMTP_HOST") or "smtp.gmail.com"
    port = int(os.environ.get("MAIL_SMTP_PORT") or 465)
    with smtplib.SMTP_SSL(host, port, context=ssl.create_default_context(), timeout=30) as smtp:
        smtp.login(user, password)
        smtp.send_message(msg)
    print(f"Sent review mail: {subject}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
