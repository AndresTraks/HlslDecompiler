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

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0 = transpose(instances[i.sv_instanceid].world)[3];
	r1.xyz = i.position.xyz;
	r1.w = 1;
	r0.w = dot(r1, r0);
	r2 = transpose(instances[i.sv_instanceid].world)[0];
	r0.x = dot(r1, r2);
	r2.x = dot(i.normal.xyz, r2.xyz);
	r3 = transpose(instances[i.sv_instanceid].world)[1];
	r0.y = dot(r1, r3);
	r2.y = dot(i.normal.xyz, r3.xyz);
	r3 = transpose(instances[i.sv_instanceid].world)[2];
	r0.z = dot(r1, r3);
	r2.z = dot(i.normal.xyz, r3.xyz);
	o.sv_position.x = dot(r0, transpose(viewProj)[0]);
	o.sv_position.y = dot(r0, transpose(viewProj)[1]);
	o.sv_position.z = dot(r0, transpose(viewProj)[2]);
	o.sv_position.w = dot(r0, transpose(viewProj)[3]);
	r0.x = dot(r2.xyz, r2.xyz);
	r0.x = rsqrt(r0.x);
	o.normal = r0.xxx * r2.xyz;
	o.color = instances[i.sv_instanceid].color;

	return o;
}
