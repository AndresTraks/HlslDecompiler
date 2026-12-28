cbuffer Frame : register(b0)
{
	float4x4 viewProj;
};

struct Instance
{
	float4x4 world;
	float4 color;
};

StructuredBuffer<Instance> instances : register(t0);

struct VS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
	uint sv_instanceid : SV_InstanceID;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float4 color : COLOR;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4x4 world = instances[i.sv_instanceid].world;
	o.sv_position = mul(mul(float4(i.position, 1), world), viewProj);
	o.normal = normalize(mul(i.normal, (float3x3)world));
	o.color = instances[i.sv_instanceid].color;

	return o;
}
