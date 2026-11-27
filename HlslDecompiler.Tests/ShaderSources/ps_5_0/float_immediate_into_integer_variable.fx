uint selected;

AppendStructuredBuffer<float4> first : register(u1);
AppendStructuredBuffer<float4> second : register(u2);
AppendStructuredBuffer<float4> third : register(u3);

float main() : SV_Target
{
	int t0 = 0;
	if (selected == 0) {
		first.Append(1);
		t0 = 1092616192;
	}
	int2 t1;
	if (selected != 0) {
		if (selected == 1) {
			second.Append(1);
			t1.x = -1;
			t0 = 1092616192;
			t1.y = -1;
		} else {
			t1 = 0;
		}
	} else {
		t1 = -1;
	}
	float t2;
	if ((~t1.x & ~t1.y) != 0) {
		t1.x = (selected == 2 ? -1 : 0);
		if (t1.x != 0) {
			third.Append(1);
			t2 = 10;
		} else {
			t2 = asfloat(t0);
		}
	} else {
		t2 = asfloat(t0);
	}
	if (t1.x != 0) return t2;
	return 0;
}
