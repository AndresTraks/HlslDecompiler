bool useFog : register(b0);
float4 p : register(c0);
sampler2D s : register(s0);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float fog : FOG;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float3 r2;
	float3 r3;
	r0 = tex2D(s, i.texcoord.xy);
	if (useFog) {
		r1.x = saturate(i.fog.x);
		r2 = lerp(p.xyz, r0.xyz, r1.xxx);
		r0.xyz = r2.xyz;
	}
	r1.x = r0.w + -p.w;
	r1 = (r1.x >= 0) ? -0 : -1;
	clip(r1);
	r1.xyz = -r0.xyz + 0.5;
	r2 = -r0.xyz + 1;
	r2 = r2.xyz + r2.xyz;
	r1.w = 1;
	r3 = r1.www + -p.xyz;
	r2 = r2.xyz * -r3.xyz + 1;
	r0.xyz = r0.xyz * p.xyz;
	r0.xyz = r0.xyz + r0.xyz;
	o.xyz = (r1.xyz >= 0) ? r0.xyz : r2.xyz;
	o.w = r0.w;

	return o;
}
