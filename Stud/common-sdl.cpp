#include "common-sdl.h"
#include <algorithm>
#include <cstdio>
audio_async::audio_async(int len_ms) : m_len_ms(len_ms){}
audio_async::~audio_async(){
	if(m_dev_id_in){
		SDL_CloseAudioDevice(m_dev_id_in);
		SDL_QuitSubSystem(SDL_INIT_AUDIO);
	}
}
bool audio_async::init(int capture_id, int sample_rate){
	SDL_LogSetPriority(SDL_LOG_CATEGORY_APPLICATION, SDL_LOG_PRIORITY_INFO);
	if(SDL_InitSubSystem(SDL_INIT_AUDIO) < 0){
		SDL_LogError(SDL_LOG_CATEGORY_APPLICATION, "Couldn't initialize SDL: %s\n", SDL_GetError());
		return false;
	}
	SDL_SetHintWithPriority(SDL_HINT_AUDIO_RESAMPLING_MODE, "medium", SDL_HINT_OVERRIDE);
	{
		const int nDevices = SDL_GetNumAudioDevices(SDL_TRUE);
		fprintf(stderr, "%s: found %d capture devices:\n", __func__, nDevices);
		for(int i = 0; i < nDevices; i++){ fprintf(stderr, "%s:    - Capture device #%d: '%s'\n", __func__, i, SDL_GetAudioDeviceName(i, SDL_TRUE)); }
	}
	SDL_AudioSpec capture_spec_requested;
	SDL_AudioSpec capture_spec_obtained;
	SDL_zero(capture_spec_requested);
	SDL_zero(capture_spec_obtained);
	capture_spec_requested.freq = sample_rate;
	capture_spec_requested.format = AUDIO_F32;
	capture_spec_requested.channels = 1;
	capture_spec_requested.samples = 1024;
	capture_spec_requested.callback = [](void* userdata, uint8_t* stream, int len){
		const auto audio = static_cast<audio_async*>(userdata);
		audio->callback(stream, len);
	};
	capture_spec_requested.userdata = this;
	if(capture_id >= 0){
		fprintf(stderr, "%s: attempt to open capture device %d : '%s' ...\n", __func__, capture_id, SDL_GetAudioDeviceName(capture_id, SDL_TRUE));
		m_dev_id_in = SDL_OpenAudioDevice(SDL_GetAudioDeviceName(capture_id, SDL_TRUE), SDL_TRUE, &capture_spec_requested, &capture_spec_obtained, 0);
	} else{
		fprintf(stderr, "%s: attempt to open default capture device ...\n", __func__);
		m_dev_id_in = SDL_OpenAudioDevice(nullptr, SDL_TRUE, &capture_spec_requested, &capture_spec_obtained, 0);
	}
	if(!m_dev_id_in){
		fprintf(stderr, "%s: couldn't open an audio device for capture: %s!\n", __func__, SDL_GetError());
		SDL_QuitSubSystem(SDL_INIT_AUDIO);
		return false;
	}
	fprintf(stderr, "%s: obtained spec for input device (SDL Id = %d):\n", __func__, m_dev_id_in);
	fprintf(stderr, "%s:     - sample rate:       %d\n", __func__, capture_spec_obtained.freq);
	fprintf(stderr, "%s:     - format:            %d (required: %d)\n", __func__, capture_spec_obtained.format, capture_spec_requested.format);
	fprintf(stderr, "%s:     - channels:          %d (required: %d)\n", __func__, capture_spec_obtained.channels, capture_spec_requested.channels);
	fprintf(stderr, "%s:     - samples per frame: %d\n", __func__, capture_spec_obtained.samples);
	m_audio.resize((capture_spec_obtained.freq * m_len_ms) / 1000);
	return true;
}
bool audio_async::resume(){
	if(!m_dev_id_in) return false;
	{
		std::lock_guard<std::mutex> lock(m_mutex);
		if(m_running) return false;
		m_audio_pos = m_audio_len = 0;
		m_running = true;
	}
	SDL_PauseAudioDevice(m_dev_id_in, 0);
	return true;
}
bool audio_async::pause(){
	if(!m_dev_id_in) return false;
	{
		std::lock_guard<std::mutex> lock(m_mutex);
		if(!m_running) return false;
		m_running = false;
	}
	m_ready.notify_one();
	SDL_PauseAudioDevice(m_dev_id_in, 1);
	return true;
}
void audio_async::callback(uint8_t* stream, int len){
	{
		std::lock_guard<std::mutex> lock(m_mutex);
		if(!m_running) return;
		const size_t count = std::min(len / sizeof(float), m_audio.size());
		stream += len - count * sizeof(float);
		const size_t first = std::min(count, m_audio.size() - m_audio_pos);
		memcpy(m_audio.data() + m_audio_pos, stream, first * sizeof(float));
		if(first < count) memcpy(m_audio.data(), stream + first * sizeof(float), (count - first) * sizeof(float));
		m_audio_pos = (m_audio_pos + count) % m_audio.size();
		m_audio_len = std::min(m_audio_len + count, m_audio.size());
	}
	m_ready.notify_one();
}
bool audio_async::read(size_t samples, std::vector<float>& audio, bool& caughtUp){
	if(!samples || samples > m_audio.size()) return false;
	audio.resize(samples);
	std::unique_lock<std::mutex> lock(m_mutex);
	m_ready.wait(lock, [&]{ return !m_running || m_audio_len >= samples; });
	if(!m_running) return false;
	const size_t start = (m_audio_pos + m_audio.size() - m_audio_len) % m_audio.size();
	const size_t first = std::min(samples, m_audio.size() - start);
	std::copy_n(m_audio.data() + start, first, audio.data());
	if(first < samples) std::copy_n(m_audio.data(), samples - first, audio.data() + first);
	m_audio_len -= samples;
	caughtUp = m_audio_len < samples;
	return true;
}
bool sdl_poll_events(){
	SDL_Event event;
	while(SDL_PollEvent(&event)){
		switch(event.type){
			case SDL_QUIT: { return false; }
			default: break;
		}
	}
	return true;
}