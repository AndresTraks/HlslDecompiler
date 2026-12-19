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

	float4 r0;
	float4 r1;
	r0.x = (float)(uint)i.sv_instanceid;
	r0.y = r0.x * 0.370000005 + time;
	r0.x = r0.x * 0.617999971;
	r0.x = frac(r0.x);
	r0.x = r0.x * 0.200000003 + 0.800000012;
	o.color = r0.x * i.color;
	r0.x = sin(r0.y);
	r0.x = r0.x * i.position.y;
	r0.x = r0.x * 0.100000001;
	r0.yzw = float3(0, 0, 1);
	r0.xyz = r0.xyz + i.position.xyz;
	r1.x = dot(i.world, r0);
	r1.y = dot(i.world1, r0);
	r1.z = dot(i.world2, r0);
	r1.w = 1;
	o.sv_position.x = dot(r1, transpose(viewProj)[0]);
	o.sv_position.y = dot(r1, transpose(viewProj)[1]);
	o.sv_position.z = dot(r1, transpose(viewProj)[2]);
	o.sv_position.w = dot(r1, transpose(viewProj)[3]);
	r0.x = dot(i.world.xyz, i.normal.xyz);
	r0.y = dot(i.world1.xyz, i.normal.xyz);
	r0.z = dot(i.world2.xyz, i.normal.xyz);
	r0.w = dot(r0.xyz, r0.xyz);
	r0.w = rsqrt(r0.w);
	o.normal = r0.www * r0.xyz;

	return o;
}
