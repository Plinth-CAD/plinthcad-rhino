"""Release contracts exercised without credentials, Rhino, or external services."""
from pathlib import Path
import sys
import tempfile
import unittest
import zipfile

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'scripts'))
import release_checks as release

MANIFEST = 'name: PlinthForRhino\nversion: {v}\nicon: icon.png\n'


def make_package(version='0.1.0-alpha', extra=(), skip=()):
    path = Path(tempfile.mkdtemp()) / 'p.yak'
    with zipfile.ZipFile(path, 'w') as z:
        for name in release.REQUIRED_FILES:
            if name not in skip:
                z.writestr(name, MANIFEST.format(v=version) if name == 'manifest.yml' else 'x')
        for name in extra:
            z.writestr(name, 'x')
    return path


class ReleaseMetadataTests(unittest.TestCase):
    def test_alpha_publishes_from_matching_branch_as_prerelease(self):
        for v in ('0.1.0-alpha', '0.1.0-alpha.2'):
            m = release.release_metadata(v, 'v' + v, 'refs/heads/release/0.1.0-alpha')
            self.assertEqual((m['PRERELEASE'], m['MAKE_LATEST']), ('true', 'false'))
        with self.assertRaises(ValueError):
            release.release_metadata('0.1.0-alpha', 'v0.1.0-alpha', 'refs/heads/main')

    def test_stable_publishes_from_main_as_latest(self):
        m = release.release_metadata('1.2.3', 'v1.2.3', 'refs/heads/main')
        self.assertEqual((m['PRERELEASE'], m['MAKE_LATEST']), ('false', 'true'))
        with self.assertRaises(ValueError):
            release.release_metadata('1.2.3', 'v1.2.3', 'refs/heads/release/1.2.3-alpha')

    def test_rejects_bad_version_or_tag(self):
        for v, t in (('1.2', 'v1.2'), ('1.2.3-beta', 'v1.2.3-beta'), ('1.2.3', '1.2.3')):
            with self.assertRaises(ValueError):
                release.release_metadata(v, t, 'refs/heads/main')


class SourceTests(unittest.TestCase):
    def test_repo_versions_are_in_step(self):
        self.assertRegex(release.verify_source_versions(ROOT), release.VERSION_RE)


class PackageTests(unittest.TestCase):
    def test_good_package_passes(self):
        release.verify_package(make_package(), '0.1.0-alpha')

    def test_bad_packages_fail(self):
        for pkg in (make_package(skip=('icon.png',)), make_package(extra=('net8.0/RhinoCommon.dll',)),
                    make_package(version='9.9.9')):
            with self.assertRaises(ValueError):
                release.verify_package(pkg, '0.1.0-alpha')


class CiProvenanceTests(unittest.TestCase):
    def test_select_run_needs_exact_green_push(self):
        run = {'headSha': 'a', 'headBranch': 'main', 'event': 'push', 'conclusion': 'success', 'databaseId': 7}
        self.assertEqual(release.select_build_run([run], 'a', 'main'), 7)
        with self.assertRaises(ValueError):
            release.select_build_run([dict(run, event='pull_request')], 'a', 'main')

    def test_artifact_must_be_unique_live_nonempty(self):
        ok = {'name': 'yak-packages', 'expired': False, 'size_in_bytes': 5, 'id': 3}
        self.assertEqual(release.verify_artifact({'artifacts': [ok]}), 3)
        with self.assertRaises(ValueError):
            release.verify_artifact({'artifacts': [dict(ok, expired=True)]})

    def test_listing_versions(self):
        self.assertEqual(release.listing_versions('PlinthForRhino (0.1.0-alpha, 0.2.0)\n'), {'0.1.0-alpha', '0.2.0'})
        self.assertEqual(release.listing_versions('nothing found'), set())
        with self.assertRaises(ValueError):
            release.listing_versions('PlinthForRhino (1.0.0)\nPlinthForRhino (1.0.1)\n')


if __name__ == '__main__':
    unittest.main()
