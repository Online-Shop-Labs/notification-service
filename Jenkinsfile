
pipeline {
    agent any

    options {
        timestamps()
        disableConcurrentBuilds()
        timeout(time: 45, unit: 'MINUTES')
    }

    environment {
        AWS_REGION = 'ap-south-2'
        AWS_ACCOUNT_ID = '687159378885'
        ECR_REPOSITORY = 'cartnova/notification-service'
        ECR_REGISTRY = '687159378885.dkr.ecr.ap-south-2.amazonaws.com'
        IMAGE_URI = '687159378885.dkr.ecr.ap-south-2.amazonaws.com/cartnova/notification-service'
        K8S_NAMESPACE = 'dev'
        K8S_CLUSTER = 'cartnova-k3s'
        HELM_REPO = 'https://github.com/Online-Shop-Labs/helm-charts.git'
        HELM_CHART = 'notification-service'
    }

    stages {
        stage('Checkout') {
            steps {
                checkout scm

                sh '''
                    set -eu
                    test -f NotificationService.csproj
                    test -f Program.cs
                    test -f Dockerfile
                    test -f tests/NotificationService.Tests/NotificationService.Tests.csproj
                    test -f Jenkinsfile
                    echo "Notification service source verified."
                '''
            }
        }

        stage('Build and Unit Tests') {
            steps {
                withCredentials([
                    string(
                        credentialsId: 'cartnova-sonar-token',
                        variable: 'SONAR_TOKEN'
                    )
                ]) {
                    withSonarQubeEnv('CartNova-SonarQube') {
                        sh '''
                            set -eu

                            HOST_UID="$(id -u)"
                            HOST_GID="$(id -g)"

                            docker run --rm \
                              --user 0:0 \
                              -e HOST_UID="$HOST_UID" \
                              -e HOST_GID="$HOST_GID" \
                              -e HOME=/root \
                              -e DOTNET_CLI_HOME=/root/.dotnet \
                              -e XDG_RUNTIME_DIR=/tmp/dotnet-runtime \
                              -e DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
                              -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
                              -e DOTNET_NOLOGO=1 \
                              -e NUGET_PACKAGES=/tmp/nuget-packages \
                              -e SONAR_TOKEN="$SONAR_TOKEN" \
                              -e SONAR_HOST_URL="http://172.17.0.1:9000" \
                              -v "$WORKSPACE:/src" \
                              -w /src \
                              mcr.microsoft.com/dotnet/sdk:8.0 \
                              bash -lc '
                                set -euo pipefail

                                # Restore Jenkins ownership even if a command fails.
                                trap "chown -R $HOST_UID:$HOST_GID /src" EXIT

                                mkdir -p \
                                  /tmp/dotnet-runtime \
                                  /tmp/dotnet-tools \
                                  /tmp/nuget-packages \
                                  /root/.dotnet

                                chmod 700 /tmp/dotnet-runtime
                                chmod 700 /root/.dotnet

                                export HOME=/root
                                export DOTNET_CLI_HOME=/root/.dotnet
                                export XDG_RUNTIME_DIR=/tmp/dotnet-runtime
                                export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
                                export DOTNET_CLI_TELEMETRY_OPTOUT=1
                                export DOTNET_NOLOGO=1
                                export NUGET_PACKAGES=/tmp/nuget-packages
                                export PATH="/tmp/dotnet-tools:$PATH"

                                echo "Checking .NET SDK..."
                                dotnet --info

                                echo "Installing SonarScanner for .NET..."
                                dotnet tool install \
                                  --tool-path /tmp/dotnet-tools \
                                  dotnet-sonarscanner

                                echo "Starting SonarQube analysis..."
                                dotnet sonarscanner begin \
                                  /k:"cartnova-notification-service" \
                                  /n:"CartNova Notification Service" \
                                  /d:sonar.host.url="$SONAR_HOST_URL" \
                                  /d:sonar.token="$SONAR_TOKEN"

                                echo "Building application..."
                                dotnet build NotificationService.csproj \
                                  --configuration Release

                                echo "Running NUnit tests..."
                                dotnet test \
                                  tests/NotificationService.Tests/NotificationService.Tests.csproj \
                                  --configuration Release \
                                  --logger "trx;LogFileName=notification-tests.trx"

                                echo "Completing SonarQube analysis..."
                                dotnet sonarscanner end \
                                  /d:sonar.token="$SONAR_TOKEN"

                                echo "Build, tests and SonarQube analysis completed."
                              '
                        '''
                    }
                }
            }
        }

        stage('Quality Gate') {
            steps {
                timeout(time: 10, unit: 'MINUTES') {
                    waitForQualityGate(abortPipeline: true)
                }
            }
        }

        stage('Trivy Filesystem Scan') {
            steps {
                sh '''
                    set -eu
                    trivy fs \
                      --scanners vuln,secret,misconfig \
                      --exit-code 0 \
                      --no-progress \
                      .
                    echo "Filesystem scan completed. Findings are informational."
                '''
            }
        }

        stage('Docker Build') {
            steps {
                sh '''
                    set -eu
                    docker build \
                      --pull \
                      --tag "$IMAGE_URI:$BUILD_NUMBER" \
                      .

                    docker image inspect "$IMAGE_URI:$BUILD_NUMBER" \
                      --format 'Image ID: {{.Id}}'
                '''
            }
        }

        stage('Trivy Image Scan') {
            steps {
                sh '''
                    set -eu
                    trivy image \
                      --scanners vuln,secret,misconfig \
                      --exit-code 0 \
                      --no-progress \
                      "$IMAGE_URI:$BUILD_NUMBER"
                    echo "Image scan completed. Findings are informational."
                '''
            }
        }

        stage('Push Image to AWS ECR') {
            steps {
                withCredentials([
                    usernamePassword(
                        credentialsId: 'cartnova-aws-credentials',
                        usernameVariable: 'AWS_ACCESS_KEY_ID',
                        passwordVariable: 'AWS_SECRET_ACCESS_KEY'
                    )
                ]) {
                    sh '''
                        set -eu
                        export AWS_DEFAULT_REGION="$AWS_REGION"

                        aws sts get-caller-identity

                        aws ecr get-login-password \
                          --region "$AWS_REGION" |
                          docker login \
                            --username AWS \
                            --password-stdin "$ECR_REGISTRY"

                        docker push "$IMAGE_URI:$BUILD_NUMBER"

                        aws ecr describe-images \
                          --repository-name "$ECR_REPOSITORY" \
                          --image-ids imageTag="$BUILD_NUMBER" \
                          --region "$AWS_REGION" \
                          --query 'imageDetails[0].{Digest:imageDigest,Tags:imageTags}' \
                          --output table
                    '''
                }
            }
        }

        stage('Prepare Kubernetes Access') {
            steps {
                withCredentials([
                    string(
                        credentialsId: 'cartnova-k3s-deployer-token',
                        variable: 'K8S_TOKEN'
                    )
                ]) {
                    sh '''
                        set -eu
                        export KUBECONFIG="$WORKSPACE/.kubeconfig"

                        test -f /etc/jenkins/kubernetes/server-ca.crt

                        kubectl config set-cluster "$K8S_CLUSTER" \
                          --server=https://127.0.0.1:6443 \
                          --certificate-authority=/etc/jenkins/kubernetes/server-ca.crt \
                          --embed-certs=true

                        kubectl config set-credentials jenkins-deployer \
                          --token="$K8S_TOKEN"

                        kubectl config set-context cartnova-dev \
                          --cluster="$K8S_CLUSTER" \
                          --user=jenkins-deployer \
                          --namespace="$K8S_NAMESPACE"

                        kubectl config use-context cartnova-dev
                        kubectl get pods --namespace="$K8S_NAMESPACE"
                    '''
                }
            }
        }

        stage('Prepare ECR Image Pull Secret') {
            steps {
                withCredentials([
                    usernamePassword(
                        credentialsId: 'cartnova-aws-credentials',
                        usernameVariable: 'AWS_ACCESS_KEY_ID',
                        passwordVariable: 'AWS_SECRET_ACCESS_KEY'
                    ),
                    string(
                        credentialsId: 'cartnova-k3s-deployer-token',
                        variable: 'K8S_TOKEN'
                    )
                ]) {
                    sh '''
                        set -eu
                        export AWS_DEFAULT_REGION="$AWS_REGION"
                        export KUBECONFIG="$WORKSPACE/.kubeconfig"

                        ECR_PASSWORD="$(aws ecr get-login-password --region "$AWS_REGION")"

                        kubectl create secret docker-registry cartnova-ecr-secret \
                          --namespace="$K8S_NAMESPACE" \
                          --docker-server="$ECR_REGISTRY" \
                          --docker-username=AWS \
                          --docker-password="$ECR_PASSWORD" \
                          --dry-run=client \
                          --output=yaml |
                          kubectl apply -f -

                        unset ECR_PASSWORD
                        echo "ECR image pull secret is ready."
                    '''
                }
            }
        }

        stage('Deploy to Kubernetes Dev') {
            steps {
                sh '''
                    set -eu
                    export KUBECONFIG="$WORKSPACE/.kubeconfig"

                    HELM_REPO_DIR="$WORKSPACE/helm-charts"

                    rm -rf "$HELM_REPO_DIR"
                    git clone --depth 1 "$HELM_REPO" "$HELM_REPO_DIR"

                    helm lint "$HELM_REPO_DIR/$HELM_CHART"

                    helm template notification-service \
                      "$HELM_REPO_DIR/$HELM_CHART" \
                      --namespace "$K8S_NAMESPACE" \
                      --set image.repository="$IMAGE_URI" \
                      --set image.tag="$BUILD_NUMBER"

                    helm upgrade --install notification-service \
                      "$HELM_REPO_DIR/$HELM_CHART" \
                      --namespace "$K8S_NAMESPACE" \
                      --set image.repository="$IMAGE_URI" \
                      --set image.tag="$BUILD_NUMBER" \
                      --wait \
                      --timeout 5m
                '''
            }
        }

        stage('Verify Kubernetes Deployment') {
            steps {
                sh '''
                    set -eu
                    export KUBECONFIG="$WORKSPACE/.kubeconfig"

                    kubectl rollout status \
                      deployment/notification-service \
                      --namespace="$K8S_NAMESPACE" \
                      --timeout=180s

                    kubectl get deployment notification-service \
                      --namespace="$K8S_NAMESPACE"

                    kubectl get pods \
                      --namespace="$K8S_NAMESPACE" \
                      -l app.kubernetes.io/name=notification-service \
                      -o wide

                    kubectl get service notification-service \
                      --namespace="$K8S_NAMESPACE"

                    kubectl get ingress notification-service \
                      --namespace="$K8S_NAMESPACE"

                    echo "Notification service deployment verified."
                '''
            }
        }
    }

    post {
        always {
            sh '''
                set +e
                rm -f "$WORKSPACE/.kubeconfig"
                docker image rm "$IMAGE_URI:$BUILD_NUMBER" >/dev/null 2>&1
                echo "Pipeline cleanup completed."
            '''
        }

        success {
            echo 'CartNova Notification Service pipeline completed successfully.'
        }

        failure {
            echo 'CartNova Notification Service pipeline failed. Review the failed stage logs.'
        }
    }
}
