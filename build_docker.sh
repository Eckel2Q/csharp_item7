#!/bin/bash
NAMESPACE="${1:-codebase_b578_app}"
docker build -t "$NAMESPACE" .