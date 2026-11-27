uint selected;

AppendStructuredBuffer<float4> first : register(u1);
AppendStructuredBuffer<float4> second : register(u2);
AppendStructuredBuffer<float4> third : register(u3);

float main() : SV_Target
{
	float o;

	int4 r0;
	r0.x = (selected == 0) ? -1 : 0;
	if (selected == 0) {
		first.Append(float4(1, 1, 1, 1));
		r0.y = 1092616192;
	}
	if (r0.x == 0) {
		r0.x = (selected == 1) ? -1 : 0;
		if (r0.x != 0) {
			second.Append(float4(1, 1, 1, 1));
			r0.xyz = int3(-1, 1092616192, -1);
		} else {
			r0.xz = int2(0, 0);
		}
	} else {
		r0.xz = int2(-1, -1);
	}
	r0.zw = ~r0.zx;
	r0.z = r0.w & r0.z;
	if (r0.z != 0) {
		r0.x = (selected == 2) ? -1 : 0;
		if (r0.x != 0) {
			third.Append(float4(1, 1, 1, 1));
			o = 10;
		} else {
			o = asfloat(r0.y);
		}
	} else {
		o = asfloat(r0.y);
	}
	if (r0.x != 0) return o;
	o = 0;

	return o;
}
