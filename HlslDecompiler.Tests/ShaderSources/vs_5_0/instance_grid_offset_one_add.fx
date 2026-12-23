cbuffer C : register(b0)
{
	float4x4 world;
	float4x4 viewProj;
	float4 clipPlane;
};

struct VS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
	uint sv_vertexid : SV_VertexID;
	uint sv_instanceid : SV_InstanceID;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float sv_clipdistance : SV_ClipDistance;
	float3 normal : NORMAL;
	uint id : ID;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 t0 = mul(float4(i.position + 2 * float3((float)(i.sv_instanceid & 7), 0, (float)(i.sv_instanceid >> 3)), 1), world);
	o.sv_position = mul(t0, viewProj);
	o.sv_clipdistance = dot(t0, clipPlane);
	o.normal = mul(i.normal, (float3x3)world);
	o.id = i.sv_vertexid | (i.sv_instanceid << 16);

	return o;
}
