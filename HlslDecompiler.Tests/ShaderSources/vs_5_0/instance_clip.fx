cbuffer Params : register(b0)
{
	float4x4 viewProjection;
	float4 planes[2];
};

struct Instance
{
	float4x4 world;
	float4 tint;
};

StructuredBuffer<Instance> instances : register(t0);

struct VS_IN
{
	float3 position : POSITION;
	uint sv_instanceid : SV_InstanceID;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float4 color : COLOR;
	float2 sv_clipdistance : SV_ClipDistance;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 t0 = mul(float4(i.position, 1), instances[i.sv_instanceid].world);
	o.sv_position = mul(t0, viewProjection);
	o.color = instances[i.sv_instanceid].tint;
	o.sv_clipdistance = float2(dot(t0, planes[0]), dot(t0, planes[1]));

	return o;
}
