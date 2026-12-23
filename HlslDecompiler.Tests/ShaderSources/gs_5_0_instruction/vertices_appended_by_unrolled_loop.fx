cbuffer C : register(b0)
{
	float4x4 viewProj;
	float4 plane;
};

struct GS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct GS_OUT0
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float sv_clipdistance : SV_ClipDistance;
};

struct GS_OUT1
{
	float3 position : POSITION;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout PointStream<GS_OUT0> stream0, inout PointStream<GS_OUT1> stream1)
{
	GS_OUT0 o0;
	GS_OUT1 o1;

	float4 r0;
	float r1;
	r0.xyz = i[0].position.xyz;
	r0.w = 1;
	r1 = dot(r0, transpose(viewProj)[0]);
	o0.sv_position.x = r1.x;
	r1 = dot(r0, transpose(viewProj)[1]);
	o0.sv_position.y = r1.x;
	r1 = dot(r0, transpose(viewProj)[2]);
	o0.sv_position.z = r1.x;
	r1 = dot(r0, transpose(viewProj)[3]);
	r0.x = dot(r0, plane);
	o0.sv_position.w = r1.x;
	o0.normal = i[0].normal.xyz;
	o0.sv_clipdistance = r0.x;
	stream0.Append(o0);
	r0.xyz = i[1].position.xyz;
	r0.w = 1;
	r1 = dot(r0, transpose(viewProj)[0]);
	o0.sv_position.x = r1.x;
	r1 = dot(r0, transpose(viewProj)[1]);
	o0.sv_position.y = r1.x;
	r1 = dot(r0, transpose(viewProj)[2]);
	o0.sv_position.z = r1.x;
	r1 = dot(r0, transpose(viewProj)[3]);
	r0.x = dot(r0, plane);
	o0.sv_position.w = r1.x;
	o0.normal = i[1].normal.xyz;
	o0.sv_clipdistance = r0.x;
	stream0.Append(o0);
	r0.xyz = i[2].position.xyz;
	r0.w = 1;
	r1 = dot(r0, transpose(viewProj)[0]);
	o0.sv_position.x = r1.x;
	r1 = dot(r0, transpose(viewProj)[1]);
	o0.sv_position.y = r1.x;
	r1 = dot(r0, transpose(viewProj)[2]);
	o0.sv_position.z = r1.x;
	r1 = dot(r0, transpose(viewProj)[3]);
	r0.x = dot(r0, plane);
	o0.sv_position.w = r1.x;
	o0.normal = i[2].normal.xyz;
	o0.sv_clipdistance = r0.x;
	stream0.Append(o0);
	r0.xyz = i[1].position.xyz + i[0].position.xyz;
	r0.xyz = r0.xyz + i[2].position.xyz;
	r0.xyz = r0.xyz * float3(0.333333343, 0.333333343, 0.333333343);
	o1.position = r0.xyz;
	stream1.Append(o1);
}
