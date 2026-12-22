struct Light
{
	float3 pos;
	float radius;
	float3 color;
	float pad;
};

cbuffer C : register(b0)
{
	Light lights[16];
	uint lightCount;
	float3 eye;
};

SamplerState s;
Texture2D albedoTex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 position : POSITION;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	int4 r1;
	int4 r2;
	float4 r3;
	float4 r4;
	float3 r5;
	r0.x = dot(i.normal.xyz, i.normal.xyz);
	r0.x = rsqrt(r0.x);
	r0.xyz = r0.xxx * i.normal.xyz;
	r1.xyz = asint(-(i.position.xyz) + eye.xyz);
	r0.w = dot(asfloat(r1.xyz), asfloat(r1.xyz));
	r0.w = rsqrt(r0.w);
	r2.xyz = int3(0, 0, 0);
	r1.w = 0;
	while (true) {
		r2.w = ((uint)r1.w >= lightCount) ? -1 : 0;
		if (r2.w != 0) break;
		r2.w = r1.w << 1;
		r3.xyz = -(i.position.xyz) + lights[r2.w / 2].pos.xyz;
		r3.w = dot(r3.xyz, r3.xyz);
		r3.w = sqrt(r3.w);
		r3.xyz = r3.xyz / r3.www;
		r3.w = r3.w / lights[r2.w / 2].radius;
		r3.w = saturate(-(r3.w) + 1);
		r4.xyz = asfloat(r1.xyz) * r0.www + r3.xyz;
		r4.w = dot(r4.xyz, r4.xyz);
		r4.w = rsqrt(r4.w);
		r4.xyz = r4.www * r4.xyz;
		r3.w = r3.w * r3.w;
		r5 = r3.www * lights[r2.w / 2].color.xyz;
		r2.w = asint(saturate(dot(r0.xyz, r3.xyz)));
		r3.x = saturate(dot(r0.xyz, r4.xyz));
		r3.x = log2(r3.x);
		r3.x = r3.x * 32;
		r3.x = exp2(r3.x);
		r2.w = asint(asfloat(r2.w) + r3.x);
		r2.xyz = asint(r5.xyz * asfloat(r2.www) + asfloat(r2.xyz));
		r1.w = r1.w + 1;
	}
	r0.xyz = albedoTex.Sample(s, i.texcoord.xy).xyz;
	o.xyz = r0.xyz * asfloat(r2.xyz);
	o.w = 1;

	return o;
}
