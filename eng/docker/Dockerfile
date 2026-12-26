ARG POSTGRES_IMAGE=postgres:19

FROM ${POSTGRES_IMAGE}

RUN apt-get update \
    && apt-get install -y --no-install-recommends "postgresql-${PG_MAJOR}-cron" \
    && rm -rf /var/lib/apt/lists/*

COPY postgres/init/*.sh /docker-entrypoint-initdb.d/
COPY postgres/init/*.sql /etc/postgresql/init/
COPY postgres/custom-entrypoint.sh /usr/local/bin/
COPY postgres/*.conf /etc/postgresql/

RUN chmod +x /docker-entrypoint-initdb.d/*.sh /usr/local/bin/custom-entrypoint.sh

ENTRYPOINT ["custom-entrypoint.sh"]
CMD ["postgres"]
