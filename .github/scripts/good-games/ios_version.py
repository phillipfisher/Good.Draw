"""Print the version, and a build number above every build Apple already has for it."""
import os

import app
import app_store


def next_build(existing, run, attempt):
    """GitHub's run number, unless Apple already has a higher one."""
    majors = [int(b.split(".")[0]) for b in existing if b.split(".")[0].isdigit()]
    return f"{max(run, max(majors, default=0) + 1)}.{attempt}"


def main():
    version = app.source_version()
    run, attempt = int(os.environ["GITHUB_RUN_NUMBER"]), int(os.environ["GITHUB_RUN_ATTEMPT"])
    existing = []
    if os.environ.get("APP_STORE_CONNECT_PRIVATE_KEY"):
        with app_store.connect() as api:
            app_store.verify_app(api, app_store.load())
            builds = api.list("/v1/builds", **{"filter[app]": app_store.load()["appId"], "filter[preReleaseVersion.version]": version})
            existing = [b["attributes"]["version"] for b in builds]
    print(f"export APP_VERSION={version}\nexport APP_BUILD_NUMBER={next_build(existing, run, attempt)}")


if __name__ == "__main__":
    app_store.run(main)
