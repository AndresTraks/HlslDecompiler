uint count;
float4 a;

SamplerState linearClamp;
Texture2D sceneColor : register(t3);

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = sceneColor.Sample(linearClamp, texcoord);
	bool t1;
	if (count != 0) {
		t0.x += a.x;
		t1 = count <= 1;
		if (!t1) {
			t0.y += a.y;
		}
	} else {
		t1 = true;
	}
	if (!t1) {
		t0.z += a.z;
	}
	return t0;
}
