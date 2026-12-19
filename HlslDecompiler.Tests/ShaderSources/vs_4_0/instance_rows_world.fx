cbuffer C : register(b0)
{
	float4x4 viewProj;
	float time;
};

struct VS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
	float4 world : WORLD;
	float4 world1 : WORLD1;
	float4 world2 : WORLD2;
	float4 color : COLOR;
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

	float t0 = 0.200000003 * frac(0.617999971 * (float)i.sv_instanceid) + 0.800000012;
	float t1 = 0.100000001 * (i.position.y * sin(0.370000005 * (float)i.sv_instanceid + time)) + i.position.x;
	float3 t2 = mul(float3x4(i.world, i.world1, i.world2), float4(t1, i.position.yz, 1));
	o.sv_position = mul(float4(t2, 1), viewProj);
	o.normal = normalize(mul(float3x3(i.world.xyz, i.world1.xyz, i.world2.xyz), i.normal));
	o.color = t0 * i.color;

	return o;
}
