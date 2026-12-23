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
	float4 t0 = tex2D(s, i.texcoord);
	if (useFog) {
		t0.xyz = lerp(p.xyz, t0.xyz, saturate(i.fog));
	}
	if (t0.w < p.w) discard;
	return float4(t0.xyz <= 0.5 ? 2 * t0.xyz * p.xyz : 2 * (1 - t0.xyz) * -(1 - p.xyz) + 1, t0.w);
}
