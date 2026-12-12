#!/bin/zsh
target="$(cd "$(dirname "$0")/.." && pwd)/src/ReceiptPocket/Resources/Raw/ai.env"
printf "API anahtarini yapistir ve Enter'a bas (ekranda gorunmez): "
read -rs apiKey
echo
apiKey="${apiKey//[[:space:]]/}"
apiKey="${apiKey#ANTHROPIC_API_KEY=}"
if [[ -z "$apiKey" ]]; then
  echo "Bos girildi, kaydedilmedi."
  exit 1
fi
if [[ "$apiKey" != sk-ant-* ]]; then
  echo "Uyari: anahtar sk-ant- ile baslamiyor; Anthropic anahtari olmayabilir."
fi
httpCode=$(curl -s -o /dev/null -w "%{http_code}" https://api.anthropic.com/v1/models \
  -H "x-api-key: $apiKey" -H "anthropic-version: 2023-06-01")
if [[ "$httpCode" != "200" ]]; then
  echo "Anthropic anahtari reddetti (HTTP $httpCode). Kaydedilmedi; console.anthropic.com'dan anahtari kontrol et."
  unset apiKey
  exit 1
fi
umask 077
printf 'ANTHROPIC_API_KEY=%s\n' "$apiKey" > "$target"
unset apiKey
echo "Anahtar dogrulandi ve kaydedildi."
