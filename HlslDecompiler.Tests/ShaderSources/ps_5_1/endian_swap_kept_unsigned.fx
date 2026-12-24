cbuffer Fetch : register(b1, space1)
{
	uint slot;
	uint endian;
};

Texture2D<uint4> fetches[16] : register(t0, space2);

uint4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	uint4 t0 = fetches[slot].Load(int3((int2)sv_position.xy, 0));
	if (endian == 1) {
		t0.x = ((t0.x << 8) & 0xff00ff00) + ((t0.x >> 8) & 0xff00ff);
	}
	uint t1;
	if (endian == 2) {
		t1 = (t0.x >> 16) | (t0.x << 16);
	} else {
		t1 = t0.x;
	}
	if (endian == 1) {
		t0.y = ((t0.y << 8) & 0xff00ff00) + ((t0.y >> 8) & 0xff00ff);
	}
	uint t2;
	if (endian == 2) {
		t2 = (t0.y >> 16) | (t0.y << 16);
	} else {
		t2 = t0.y;
	}
	if (endian == 1) {
		t0.z = ((t0.z << 8) & 0xff00ff00) + ((t0.z >> 8) & 0xff00ff);
	}
	uint t3;
	if (endian == 2) {
		t3 = (t0.z >> 16) | (t0.z << 16);
	} else {
		t3 = t0.z;
	}
	if (endian == 1) {
		t0.w = ((t0.w << 8) & 0xff00ff00) + ((t0.w >> 8) & 0xff00ff);
	}
	if (endian == 2) {
		return uint4(t1, t2, t3, (t0.w >> 16) | (t0.w << 16));
	} else {
		return uint4(t1, t2, t3, t0.w);
	}
}
