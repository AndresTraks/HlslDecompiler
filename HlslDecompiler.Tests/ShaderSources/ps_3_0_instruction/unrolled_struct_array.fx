struct struct1
{
	float4 pos;
	float4 color;
};

struct1 lights[4] : register(c0);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float3 r1;
	float3 r2;
	r0.xyz = lights[1].pos.xyz + -i.texcoord1.xyz;
	r1 = normalize(r0.xyz);
	r0.x = saturate(dot(i.texcoord.xyz, r1.xyz));
	r0.xyz = r0.xxx * lights[1].color.xyz;
	r1 = lights[0].pos.xyz + -i.texcoord1.xyz;
	r2 = normalize(r1.xyz);
	r0.w = saturate(dot(i.texcoord.xyz, r2.xyz));
	r0.xyz = lights[0].color.xyz * r0.www + r0.xyz;
	r1 = lights[2].pos.xyz + -i.texcoord1.xyz;
	r2 = normalize(r1.xyz);
	r0.w = saturate(dot(i.texcoord.xyz, r2.xyz));
	r0.xyz = lights[2].color.xyz * r0.www + r0.xyz;
	r1 = lights[3].pos.xyz + -i.texcoord1.xyz;
	r2 = normalize(r1.xyz);
	r0.w = saturate(dot(i.texcoord.xyz, r2.xyz));
	o.xyz = lights[3].color.xyz * r0.www + r0.xyz;
	o.w = 1;

	return o;
}
