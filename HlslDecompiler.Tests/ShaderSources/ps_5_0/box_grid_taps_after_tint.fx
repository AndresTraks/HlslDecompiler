cbuffer C : register(b0)
{
	float2 texel;
	float4 tint;
};

SamplerState s;
Texture2D tex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = tint;
	[unroll]
	for (int i_ = 0; i_ < 3; i_++) {
		[unroll]
		for (int j = 0; j < 2; j++) {
			t0 += tex.Sample(s, float2(j, i_) * texel + i.texcoord);
		}
	}
	return t0;
}
