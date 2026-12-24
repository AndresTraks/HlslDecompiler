int count : register(i0);
float4 colors[8];

struct PS_IN
{
	float texcoord : TEXCOORD;
	float vface : VFACE;
};

float4 main(PS_IN i) : COLOR
{
	float t0 = i.vface >= 0 ? 1 : -1;
	float4 t1 = 0;
	for (int i_ = 0; i_ < count; i_++) {
		float t2 = 0.125 * (float)i_ >= i.texcoord ? 0 : 1;
		t1 += t2 * colors[i_].zyxw;
	}
	return t0 <= 0 ? t1 : t1.zyxw;
}
