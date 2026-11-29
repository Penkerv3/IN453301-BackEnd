<!-- 2.1 -->
|METHOD|                  URL                   |Ma thanh cong |                 Ma that bai                |
|GET   |/api/v1/courses/{courseId}/registrations|200 OK        |400 Bad Request. 404 Not Found              |
|POST  |/api/v1/courses/{courseId}/registrations|201 Created   |400 Bad Request. 404 Not Found, 409 Conflict|
|PATCH |/api/v1/registrations/{id}/confirm		|200 OK        |400 Bad Request, 404 Not Found              |
|DELETE|/api/v1/registrations/{id}				|204 No Content|404 Not Found, 409 Conflict                 |

<!-- 2.2 -->
POST /api/v1/courses/2/registrations
{ "memberId": 3 }

201 Created
{ "id": 7, "memberId": 3, "courseId": 2, "status": "pending" }

409 Conflict
{
  "type": "https://eduuhub.dthu.edu.vn/errors/member-already-registration",
  "title": "Member already registration",
  "status": 409,
  "detail": "Member 3 is already registration for course 2."
}