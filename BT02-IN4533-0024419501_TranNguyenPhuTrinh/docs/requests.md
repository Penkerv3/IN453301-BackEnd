<!-- 3.1 -->
curl -i http://localhost:5000/api/v1/courses/1/registrations

curl -i -X POST http://localhost:5001/api/v1/courses/1/registrations \
		-H Content-Type: application/json" -d "{"memberId": 2}"

curl -i -X PACTH http://localhost:5001/api/v1/courses/1/registrations \
		
curl -i -X DELETE http://localhost:5001/api/v1/courses/1/registrations \


