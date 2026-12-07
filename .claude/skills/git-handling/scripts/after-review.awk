# Inserts the bullets file into the '## After review' section of a PR description.
# Vars: bullets (path), has_section (1 if the section already exists).
# Existing section: bullets are appended at its end (before the next '## ' heading or the
# '🤖 ' footer). Missing section: it is created before the footer, or at the end.

function emit(   line) {
    while ((getline line < bullets) > 0) {
        print line
    }
    close(bullets)
    done = 1
}

function flush_blanks() {
    for (; blanks > 0; blanks--) {
        print ""
    }
}

has_section && /^## After review$/ { print; in_section = 1; next }

in_section && /^[[:space:]]*$/ { blanks++; next }

in_section && (/^## / || /^🤖 /) { emit(); print ""; blanks = 0; in_section = 0 }

in_section { flush_blanks(); print; next }

!done && !has_section && /^🤖 / { print "## After review"; emit(); print "" }

{ print }

END {
    if (in_section) {
        emit()
    }
    else if (!done) {
        print ""
        print "## After review"
        emit()
    }
}
