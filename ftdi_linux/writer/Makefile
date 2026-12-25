PYTHON ?= python3

.PHONY: test compile help

test:
	PYTHONDONTWRITEBYTECODE=1 $(PYTHON) -m unittest discover -v

compile:
	$(PYTHON) -m compileall -q gwriter tests

help:
	$(PYTHON) -m gwriter --help
