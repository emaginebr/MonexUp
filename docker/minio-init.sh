#!/bin/bash
# Cria o bucket do MonexUp no MinIO local e libera leitura anonima dos objetos (imagens publicas em dev).
set -eu

ENDPOINT="http://minio:9000"
BUCKET="${BUCKET:-monexup}"

until aws --endpoint-url "$ENDPOINT" s3api list-buckets > /dev/null 2>&1; do
  echo "Aguardando MinIO..."
  sleep 2
done

if ! aws --endpoint-url "$ENDPOINT" s3api head-bucket --bucket "$BUCKET" > /dev/null 2>&1; then
  aws --endpoint-url "$ENDPOINT" s3api create-bucket --bucket "$BUCKET"
fi

POLICY=$(cat <<EOF
{"Version":"2012-10-17","Statement":[{"Effect":"Allow","Principal":{"AWS":["*"]},"Action":["s3:GetObject"],"Resource":["arn:aws:s3:::${BUCKET}/*"]}]}
EOF
)
aws --endpoint-url "$ENDPOINT" s3api put-bucket-policy --bucket "$BUCKET" --policy "$POLICY"
echo "Bucket $BUCKET pronto (leitura publica)."
