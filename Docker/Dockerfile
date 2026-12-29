FROM ubuntu:latest

ARG GROUP_USER=nooterdooter
ARG GUI_UID=1000
ARG HOME_DIR=/home/${GROUP_USER}
ARG DEBIAN_FRONTEND=noninteractive

RUN apt-get update

# Timezone Setup
ARG TZ=America/Chicago
RUN apt-get -y install tzdata

# Locale setup
RUN apt-get -y install locales

ENV LANG en_US.UTF-8

RUN sed -i -e 's/# en_US.UTF-8 UTF-8/en_US.UTF-8 UTF-8/' /etc/locale.gen && \
    dpkg-reconfigure locales && \
    update-locale

ARG APPS="expect curl wget git nano software-properties-common"

RUN apt-get update && apt-get upgrade -y
RUN apt-get install ${APPS} -y

# .NET Install
RUN add-apt-repository ppa:dotnet/backports -y
RUN apt-get update
RUN apt-get install dotnet-sdk-11.0 -y

ENV PATH="${HOME_DIR}/.dotnet/tools:${PATH}"

RUN mkdir ${HOME_DIR}
COPY steamcmd_install.exp ${HOME_DIR}/steamcmd_install.exp
COPY steamcmd_install.sh ${HOME_DIR}/steamcmd_install.sh
COPY startup.sh ${HOME_DIR}/startup.sh
COPY repo_install.steam_script ${HOME_DIR}/repo_install.steam_script
RUN chmod a+x ${HOME_DIR}/steamcmd_install.sh ${HOME_DIR}/steamcmd_install.exp ${HOME_DIR}/startup.sh

# steamcmd install
RUN add-apt-repository -y multiverse
RUN dpkg --add-architecture i386
RUN apt-get update
RUN DEBIAN_FRONTEND=Readline expect ${HOME_DIR}/steamcmd_install.exp

ENV PATH="/usr/games:${PATH}"

RUN groupmod -n ${GROUP_USER} ubuntu
RUN usermod -l ${GROUP_USER} ubuntu
RUN chgrp ${GROUP_USER} ${HOME_DIR}/ -R
RUN chown ${GROUP_USER} ${HOME_DIR}/ -R
WORKDIR ${HOME_DIR}/
USER ${GROUP_USER}
RUN dotnet tool install ilspycmd --global
ENTRYPOINT ["/home/nooterdooter/startup.sh"]