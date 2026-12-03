
pipeline {
    agent any

    options {
        timestamps()
        disableConcurrentBuilds()
        timeout(time: 45, unit: 'MINUTES')
    }

    environment {
        AWS_REGION       = 'ap-south-2'
        AWS_ACCOUNT_ID   = '687159378885'
        ECR_REPOSITORY   = 'cartnova/notification-service'
        ECR_REGISTRY     = '687159378885.dkr.ecr.ap-south-2.amazonaws.com'
        IMAGE_URI        = '687159378885.dkr.ecr.ap-south-2.amazonaws.com/cartnova/notification-service'
        K8S_NAMESPACE    = 'dev'
        K8S_CLUSTER      = 'cartnova-k3s'
        SONAR_PROJECT_KEY = 'cartnova-notification-service'
        HELM_REPO        = 'https://github.com/Online-Shop-Labs/helm-charts.git'
        HELM_CHART       = 'notification-service'
    }

    stages {
        stage('Checkout') {
            steps {
                checkout scm

                sh '''
                    set -eu
                    echo "Checking notification service source..."
                    test -f NotificationService.csproj
                    test -f Program.cs
                    test -f Dockerfile
                    test -f tests/NotificationService.Tests/NotificationService.Tests.csproj
                    test -f Jenkinsfile
                    echo "Source structure verified."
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

                            echo "Running .NET 8 build, tests and SonarQube analysis..."

                            docker run --rm \
                              --user "$(id -u):$(id -g)" \
                              -e HOME=/tmp/dotnet-home \
                              -e DOTNET_CLI_HOME=/tmp/dotnet-home \
                              -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
                              -e DOTNET_NOLOGO=1 \
                              -e SONAR_TOKEN="$SONAR_TOKEN" \
                              -e SONAR_HOST_URL="http://172.17.0.1:9000" \
                              -v "$WORKSPACE:/src" \
                              -w /src \
                              mcr.microsoft.com/dotnet/sdk:8.0 \
                              bash -lc '
                                set -euo pipefail

                                mkdir -p /tmp/dotnet-home /tmp/dotnet-tools
                                export PATH="/tmp/dotnet-tools:$PATH"

                                dotnet --info

                                dotnet tool install \
                                  --tool-path /tmp/dotnet-tools \
                                  dotnet-sonarscanner

                                dotnet sonarscanner begin \
                                  /k:"cartnova-notification-service" \
                                  /n:"CartNova Notification Service" \
                                  /d:sonar.host.url="$SONAR_HOST_URL" \
                                  /d:sonar.token="$SONAR_TOKEN"

                                dotnet build NotificationService.csproj \
                                  --configuration Release

                                dotnet test \
                                  tests/NotificationService.Tests/NotificationService.Tests.csproj \
                                  --configuration Release \
                                  --logger "trx;LogFileName=notification-tests.trx"

                                dotnet sonarscanner end \
                                  /d:sonar.token="$SONAR_TOKEN"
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
                    echo "Scanning notification service source..."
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

                    echo "Building notification service Docker image..."

                    docker build \
                      --pull \
                      --tag "$IMAGE_URI:$BUILD_NUMBER" \
                      .

                    docker image inspect "$IMAGE_URI:$BUILD_NUMBER" \
                      --format 'Image ID: {{.Id}}'

                    echo "Docker image build completed."
                '''
            }
        }

        stage('Trivy Image Scan') {
            steps {
                sh '''
                    set -eu

                    echo "Scanning Docker image..."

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

                        echo "Verifying AWS identity..."
                        aws sts get-caller-identity

                        echo "Authenticating with ECR..."
                        aws ecr get-login-password \
                          --region "$AWS_REGION" |
                          docker login \
                            --username AWS \
                            --password-stdin "$ECR_REGISTRY"

                        echo "Pushing immutable image tag: $BUILD_NUMBER"
                        docker push "$IMAGE_URI:$BUILD_NUMBER"

                        echo "Verifying pushed image..."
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

                        echo "Checking namespace-scoped Kubernetes access..."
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

                    echo "Linting notification service Helm chart..."
                    helm lint "$HELM_REPO_DIR/$HELM_CHART"

                    echo "Validating rendered Kubernetes manifests..."
                    helm template notification-service \
                      "$HELM_REPO_DIR/$HELM_CHART" \
                      --namespace "$K8S_NAMESPACE" \
                      --set image.repository="$IMAGE_URI" \
                      --set image.tag="$BUILD_NUMBER"

                    echo "Deploying notification service..."

                    helm upgrade --install notification-service \
                      "$HELM_REPO_DIR/$HELM_CHART" \
                      --namespace "$K8S_NAMESPACE" \
                      --set image.repository="$IMAGE_URI" \
                      --set image.tag="$BUILD_NUMBER" \
                      --wait \
                      --timeout 5m

                    echo "Helm deployment completed."
                '''
            }
        }

        stage('Verify Kubernetes Deployment') {
            steps {
                sh '''
                    set -eu

                    export KUBECONFIG="$WORKSPACE/.kubeconfig"

                    echo "Waiting for notification service rollout..."

                    kubectl rollout status \
                      deployment/notification-service \
                      --namespace="$K8S_NAMESPACE" \
                      --timeout=180s

                    echo
                    echo "Deployment:"
                    kubectl get deployment notification-service \
                      --namespace="$K8S_NAMESPACE"

                    echo
                    echo "Pods:"
                    kubectl get pods \
                      --namespace="$K8S_NAMESPACE" \
                      -l app.kubernetes.io/name=notification-service \
                      -o wide

                    echo
                    echo "Service:"
                    kubectl get service notification-service \
                      --namespace="$K8S_NAMESPACE"

                    echo
                    echo "Ingress:"
                    kubectl get ingress notification-service \
                      --namespace="$K8S_NAMESPACE"

                    echo
                    echo "Notification Service deployment verified."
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
