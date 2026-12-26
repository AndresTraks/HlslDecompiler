float4x4 wvp;
float weights[4];
float texWidth;
sampler2D morphTex : register(s0);

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 position : POSITION;
	float3 texcoord : TEXCOORD;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float t0 = (i.texcoord.x + 0.5) / texWidth;
	float3 t1 = i.position.xyz;
	[loop]
	for (int i_ = 0; i_ < 4; i_++) {
		float3 t2 = tex2Dlod(morphTex, float4(t0, 0.25 * ((float)i_ + 0.5), 0, 0)).xyz;
		t1 += t2 * weights[i_];
	}
	o.position = mul(float4(t1, 1), wvp);
	o.texcoord = i.normal.xyz;

	return o;
}
