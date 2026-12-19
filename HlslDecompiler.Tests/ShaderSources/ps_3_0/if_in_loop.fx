float count;
float threshold;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = threshold - texcoord.x;
	float t1 = 0;
	float4 t2 = 0;
	for (int i = 0; i < 255; i++) {
		if (t1 >= count) {
			break;
		}
		t1 = t1 + 1;
		t2 = t0 >= 0 ? t2 : t2 + texcoord;
	}
	return t2;
}
