FROM node:24-alpine AS build
WORKDIR /app

ARG NEXT_PUBLIC_API_URL=/api
ENV NEXT_PUBLIC_API_URL=${NEXT_PUBLIC_API_URL}

COPY package*.json ./
RUN npm ci

COPY . .
RUN npm run build

FROM nginx:alpine AS runtime
COPY --from=build /app/out /usr/share/nginx/html
RUN printf 'server {\n  listen 80;\n  root /usr/share/nginx/html;\n  index index.html;\n  gzip on;\n  gzip_types text/plain text/css application/json application/javascript image/svg+xml;\n  location = /favicon.ico { return 204; access_log off; log_not_found off; }\n  location /_next/static/ {\n    expires 1y;\n    add_header Cache-Control "public, max-age=31536000, immutable";\n  }\n  location / {\n    add_header Cache-Control "no-cache, no-store, must-revalidate" always;\n    try_files $uri $uri.html $uri/index.html /index.html;\n  }\n}\n' > /etc/nginx/conf.d/default.conf
EXPOSE 80
