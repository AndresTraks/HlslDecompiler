float count;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	float4 t1 = 0;
	float4 t2 = 1;
	for (int i = 0; i < 255; i++) {
		if (t0 >= count) {
			break;
		}
		t0 = t0 + 1;
		t1 = t1 + texcoord;
		t2 = t2 * texcoord;
	}
	return t1 + t2;
}
