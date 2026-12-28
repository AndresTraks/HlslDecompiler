int n : register(i0);
float4 colour;

struct PS_IN
{
	float4 color : COLOR;
	float texcoord : TEXCOORD;
};

float4 main(PS_IN i) : COLOR
{
	float4 t0 = i.color;
	for (int j = 0; j < n; j++) {
		t0 += i.texcoord * colour;
	}
	return t0;
}
