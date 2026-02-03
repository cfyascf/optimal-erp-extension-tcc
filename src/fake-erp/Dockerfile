# Use a Linux image with python installed
FROM python:3.9-slim

WORKDIR /app

# Copy the requirements.txt reparatedly, so Docker can recognize it
# and if there are no changes to this file, it will skip this step
COPY requirements.txt .
# Install the requirements inside the container
RUN pip install --no-cache-dir -r requirements.txt

# Copy all the files in the current folder to the container
COPY . .

RUN mkdir -p /data

ENV DB_PATH=/data/fake_erp.db

EXPOSE 8000

# On container startup, runs the commands to run the App
CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]