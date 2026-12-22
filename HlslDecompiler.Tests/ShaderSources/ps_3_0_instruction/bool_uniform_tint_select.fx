float4 tint;
bool useTint;
float gamma;
sampler2D tex;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float vface : VFACE;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = tex2D(tex, i.texcoord.xy);
	r1 = r0 * tint;
	r0 = (-useTint.x >= 0) ? r0 : r1;
	r1.xyz = -r0.xyz + 1;
	r0.xyz = (i.vface > 0) ? r0.xyz : r1.xyz;
	o.w = r0.w;
	r1.x = log2(r0.x);
	r1.y = log2(r0.y);
	r1.z = log2(r0.z);
	r0.xyz = r1.xyz * gamma.xxx;
	o.x = exp2(r0.x);
	o.y = exp2(r0.y);
	o.z = exp2(r0.z);

	return o;
}
