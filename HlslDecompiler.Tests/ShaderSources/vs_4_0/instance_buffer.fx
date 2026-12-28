float4x4 viewProjection;

StructuredBuffer<float4x4> instances : register(t0);

struct VS_IN
{
	float4 position : POSITION;
	float3 normal : NORMAL;
	uint sv_instanceid : SV_InstanceID;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float3 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4x4 instance = instances[i.sv_instanceid];
	float4 t0 = mul(i.position, instance);
	o.sv_position = mul(t0, viewProjection);
	o.normal = mul(i.normal, (float3x3)instance);
	o.texcoord = t0.xyz;

	return o;
}
