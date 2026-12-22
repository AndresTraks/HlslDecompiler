cbuffer C : register(b0)
{
	float4 lights[4];
	float4 base;
};

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float r1;
	r0.x = saturate(dot(i.normal.xyz, lights[0].xyz));
	r0 = -(r0.x) * lights[0].w + base;
	r1 = saturate(dot(i.normal.xyz, lights[1].xyz));
	r0 = -(r1.x) * lights[1].w + r0;
	r1 = saturate(dot(i.normal.xyz, lights[2].xyz));
	r0 = -(r1.x) * lights[2].w + r0;
	r1 = saturate(dot(i.normal.xyz, lights[3].xyz));
	o = -(r1.x) * lights[3].w + r0;

	return o;
}
