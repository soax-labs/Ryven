FROM python:3.12-slim
WORKDIR /app
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt
COPY bot.py .
USER 65534:65534
CMD ["python", "-B", "-u", "bot.py"]
