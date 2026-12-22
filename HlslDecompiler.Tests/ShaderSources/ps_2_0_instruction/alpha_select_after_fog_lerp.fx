float4 fogColour;
sampler2D tex;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float3 r2;
	r0 = tex2D(tex, i.texcoord.xy);
	r1.w = dot(r0.xyz, float3(0.3, 0.59, 0.11));
	r2 = lerp(r0.xyz, r1.www, 0.5);
	r0.xyz = lerp(fogColour.xyz, r2.xyz, i.texcoord1.xxx);
	r1.x = -r0.w + 0.5;
	r0 = (r1.x >= 0) ? 0 : r0;
	o = r0;

	return o;
}
